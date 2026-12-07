using System.Text;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Testcontainers.PostgreSql;

namespace JoeBlogs.E2E.Tests.Infrastructure;

/// <summary>
/// One PostgreSQL container, one app instance and one headless Chromium for the
/// whole E2E run. Each test starts from an empty database (<see cref="ResetAsync"/>)
/// and seeds what it needs through the real application services.
/// </summary>
public sealed class BlogAppFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .Build();

    private BlogAppFactory? _app;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    // Mid-morning, so seeding minutes never crosses midnight; tests advance it explicitly.
    // The whole app (cookie auth included) runs on this clock. That is fine because the
    // test sign-in cookie is a session cookie: the browser never compares its expiry
    // with real time. Make it persistent and this clock would have to be real-ish.
    private static DateTimeOffset StartOfClock =>
        new(DateTime.UtcNow.Date.AddDays(-30).AddHours(9), TimeSpan.Zero);

    public string BaseUrl { get; private set; } = string.Empty;

    public TestClock Clock => App.Clock;

    private BlogAppFactory App => _app ?? throw new InvalidOperationException("The app has not started.");

    /// <summary>Where each test's Playwright trace is written; CI uploads it when a run fails.</summary>
    public static string TraceDirectory { get; } = Path.Combine(AppContext.BaseDirectory, "playwright-traces");

    public async Task InitializeAsync()
    {
        // Only this run's traces, so a failure artifact holds nothing stale.
        if (Directory.Exists(TraceDirectory))
        {
            Directory.Delete(TraceDirectory, recursive: true);
        }

        // Downloads Chromium on first run; a no-op when it is already installed (CI installs it with OS deps).
        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Playwright browser install failed with exit code {exitCode}.");
        }

        await _database.StartAsync();

        _app = new BlogAppFactory(_database.GetConnectionString(), new TestClock(StartOfClock));
        _app.StartServer(); // runs Program.cs, including the real EF Core migrations
        BaseUrl = _app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses.Single()
            .TrimEnd('/');

        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new() { Headless = true });
    }

    public async Task DisposeAsync()
    {
        // Null-safe: if start-up failed part-way (e.g. Docker not running), surface that error, not this one.
        if (_browser is not null) await _browser.DisposeAsync();
        _playwright?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
        await _database.DisposeAsync();
    }

    /// <summary>Turns a <c>Features:*</c> flag on or off in the running app.</summary>
    public void SetFeature(string flag, bool enabled) => App.Features.Set(flag, enabled);

    /// <summary>Empties the database, rewinds the clock and turns every feature flag off.</summary>
    public async Task ResetAsync()
    {
        var contexts = App.Services.GetRequiredService<IDbContextFactory<BlogDbContext>>();
        await using var db = await contexts.CreateDbContextAsync();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE \"PostTags\", \"Posts\", \"Tags\" RESTART IDENTITY CASCADE;");
        Clock.Set(StartOfClock);
        App.Features.Reset();
    }

    /// <summary>A fresh, isolated, traced browser context (own cookies). Callers own and must close it.</summary>
    public async Task<IBrowserContext> NewContextAsync()
    {
        var browser = _browser ?? throw new InvalidOperationException("The browser has not started.");
        var context = await browser.NewContextAsync(new() { BaseURL = BaseUrl });
        context.SetDefaultTimeout(10_000);
        // Hermetic: only the app under test is reachable (e.g. no Google Fonts), so
        // page loads never wait on the internet.
        await context.RouteAsync(
            url => !url.StartsWith(BaseUrl + "/", StringComparison.Ordinal),
            route => route.AbortAsync());
        await context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true });
        return context;
    }

    /// <summary>
    /// Signs <paramref name="context"/> in as <paramref name="email"/> through the test-only
    /// endpoint, standing in for the Entra ID round trip.
    /// </summary>
    public static async Task SignInAsync(IBrowserContext context, string email)
    {
        var response = await context.APIRequest.GetAsync(
            $"{BlogAppFactory.SignInPath}?email={Uri.EscapeDataString(email)}");
        if (!response.Ok)
        {
            throw new InvalidOperationException($"Test sign-in failed: {response.Status}");
        }
    }

    /// <summary>A request client with no cookies that does not follow redirects.</summary>
    public Task<IAPIRequestContext> NewApiAsync() =>
        _playwright.APIRequest.NewContextAsync(new() { BaseURL = BaseUrl, MaxRedirects = 0 });

    public async Task<TagDto> CreateTagAsync(string name)
    {
        await using var scope = App.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ITagService>()
            .CreateTagAsync(new CreateTagDto { Name = name });
        return result.Succeeded ? result.Value! : throw new InvalidOperationException($"Seeding tag '{name}' failed.");
    }

    /// <summary>Creates a post through <see cref="IPostService"/>, then moves the clock on a minute so posts have distinct times.</summary>
    public async Task<PostDto> CreatePostAsync(
        string title,
        string content,
        bool published = true,
        bool displayInFull = false,
        params TagDto[] tags)
    {
        await using var scope = App.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IPostService>().CreatePostAsync(new CreatePostDto
        {
            Title = title,
            Content = content,
            IsPublished = published,
            DisplayInFull = displayInFull,
            TagIds = tags.Select(t => t.Id).ToList(),
        });
        Clock.Advance(TimeSpan.FromMinutes(1));
        return result.Succeeded ? result.Value! : throw new InvalidOperationException($"Seeding post '{title}' failed.");
    }
}

[CollectionDefinition(Name)]
public sealed class E2ECollection : ICollectionFixture<BlogAppFixture>
{
    public const string Name = "E2E";
}

/// <summary>
/// Base for E2E tests: resets the database before each test, and closes every browser
/// context it opened afterwards, saving each one's Playwright trace.
/// </summary>
[Collection(E2ECollection.Name)]
[Trait("Category", "E2E")]
public abstract class E2ETest(BlogAppFixture app) : IAsyncLifetime
{
    private readonly List<IBrowserContext> _contexts = [];
    private readonly Dictionary<IPage, CircuitWatcher> _circuits = [];

    protected BlogAppFixture App { get; } = app;

    public Task InitializeAsync() => App.ResetAsync();

    public async Task DisposeAsync()
    {
        Directory.CreateDirectory(BlogAppFixture.TraceDirectory);
        foreach (var context in _contexts)
        {
            var trace = Path.Combine(BlogAppFixture.TraceDirectory, $"{GetType().Name}-{Guid.NewGuid():N}.zip");
            await context.Tracing.StopAsync(new() { Path = trace });
            await context.CloseAsync();
        }
    }

    /// <summary>A new page in its own browser context, anonymous or signed in as <paramref name="signedInAs"/>.</summary>
    protected async Task<IPage> NewPageAsync(string? signedInAs = null)
    {
        var context = await App.NewContextAsync();
        _contexts.Add(context); // registered first, so it is closed even if sign-in fails
        if (signedInAs is not null)
        {
            await BlogAppFixture.SignInAsync(context, signedInAs);
        }

        return await context.NewPageAsync();
    }

    /// <summary>Opens <paramref name="path"/> in a new page, anonymously or signed in as <paramref name="signedInAs"/>.</summary>
    protected async Task<(IPage Page, IResponse? Response)> OpenAsync(string path, string? signedInAs = null)
    {
        var page = await NewPageAsync(signedInAs);
        var response = await page.GotoAsync(path);
        return (page, response);
    }

    /// <summary>
    /// Opens an Interactive Server admin page as the allow-listed admin and waits until it is
    /// interactive: its circuit has delivered the first render batch.
    /// </summary>
    protected async Task<IPage> OpenAdminAsync(string path)
    {
        var page = await NewPageAsync(BlogAppFactory.AdminEmail);
        var circuit = new CircuitWatcher(page);
        await page.GotoAsync(path);
        await circuit.WaitForRenderAsync(after: 0);
        _circuits[page] = circuit;
        return page;
    }

    /// <summary>
    /// Runs <paramref name="navigate"/> (e.g. clicking an admin link) and waits until the
    /// circuit has rendered the page it leads to, so the new page's controls are live.
    /// </summary>
    protected async Task WaitForInteractiveAsync(IPage page, Func<Task> navigate)
    {
        var circuit = _circuits[page];
        var before = circuit.RenderBatches;
        await navigate();
        await circuit.WaitForRenderAsync(after: before);
    }
}

/// <summary>
/// Counts render batches the server sends over the page's Blazor circuit. A component
/// handles clicks and input only once its batch has arrived; until then the browser
/// shows the prerendered HTML, which ignores them.
/// </summary>
internal sealed class CircuitWatcher
{
    private int _renderBatches;

    public CircuitWatcher(IPage page)
    {
        Page = page;
        page.WebSocket += (_, socket) => socket.FrameReceived += (_, frame) =>
        {
            if (frame.Binary is { } bytes && Encoding.UTF8.GetString(bytes).Contains("JS.RenderBatch"))
            {
                Interlocked.Increment(ref _renderBatches);
            }
        };
    }

    public IPage Page { get; }

    public int RenderBatches => Volatile.Read(ref _renderBatches);

    public async Task WaitForRenderAsync(int after)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (RenderBatches <= after)
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException($"No Blazor render batch arrived for {Page.Url}.");
            }

            await Task.Delay(25);
        }

        // Let the browser finish applying the batch before the test acts on the page.
        await Page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => resolve()))");
    }
}
