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

    private BlogAppFactory _app = null!;
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;

    // In the past, at mid-morning, so seeding never crosses midnight or a real
    // cookie/token expiry; tests advance it explicitly.
    private static DateTimeOffset StartOfClock =>
        new(DateTime.UtcNow.Date.AddDays(-30).AddHours(9), TimeSpan.Zero);

    public string BaseUrl { get; private set; } = string.Empty;

    public TestClock Clock => _app.Clock;

    public async Task InitializeAsync()
    {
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
        await _browser.DisposeAsync();
        _playwright.Dispose();
        await _app.DisposeAsync();
        await _database.DisposeAsync();
    }

    /// <summary>Empties the database and rewinds the clock.</summary>
    public async Task ResetAsync()
    {
        var contexts = _app.Services.GetRequiredService<IDbContextFactory<BlogDbContext>>();
        await using var db = await contexts.CreateDbContextAsync();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE \"PostTags\", \"Posts\", \"Tags\" RESTART IDENTITY CASCADE;");
        Clock.Set(StartOfClock);
    }

    /// <summary>A fresh, isolated browser context (own cookies); optionally signed in as <paramref name="email"/>.</summary>
    public async Task<IPage> NewPageAsync(string? signedInAs = null)
    {
        var context = await _browser.NewContextAsync(new() { BaseURL = BaseUrl });
        context.SetDefaultTimeout(10_000);
        // Hermetic: only the app under test is reachable (e.g. no Google Fonts), so
        // page loads never wait on the internet.
        await context.RouteAsync(
            url => !url.StartsWith(BaseUrl + "/", StringComparison.Ordinal),
            route => route.AbortAsync());
        if (signedInAs is not null)
        {
            var response = await context.APIRequest.GetAsync(
                $"{BlogAppFactory.SignInPath}?email={Uri.EscapeDataString(signedInAs)}");
            if (!response.Ok)
            {
                throw new InvalidOperationException($"Test sign-in failed: {response.Status}");
            }
        }

        return await context.NewPageAsync();
    }

    /// <summary>A request client with no cookies that does not follow redirects.</summary>
    public Task<IAPIRequestContext> NewApiAsync() =>
        _playwright.APIRequest.NewContextAsync(new() { BaseURL = BaseUrl, MaxRedirects = 0 });

    public async Task<TagDto> CreateTagAsync(string name)
    {
        await using var scope = _app.Services.CreateAsyncScope();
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
        await using var scope = _app.Services.CreateAsyncScope();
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

/// <summary>Base for E2E tests: resets the database before each test and closes its browser contexts after.</summary>
[Collection(E2ECollection.Name)]
[Trait("Category", "E2E")]
public abstract class E2ETest(BlogAppFixture app) : IAsyncLifetime
{
    private readonly List<IPage> _pages = [];

    protected BlogAppFixture App { get; } = app;

    public Task InitializeAsync() => App.ResetAsync();

    public async Task DisposeAsync()
    {
        foreach (var page in _pages)
        {
            await page.Context.CloseAsync();
        }
    }

    /// <summary>Opens a page in a new browser context, anonymously or signed in as <paramref name="signedInAs"/>.</summary>
    protected async Task<(IPage Page, IResponse? Response)> OpenAsync(string path, string? signedInAs = null)
    {
        var page = await App.NewPageAsync(signedInAs);
        _pages.Add(page);
        var response = await page.GotoAsync(path);
        return (page, response);
    }

    /// <summary>
    /// Opens an Interactive Server admin page as the allow-listed admin and waits until its
    /// SignalR circuit has delivered the first render batch, i.e. until clicks and input
    /// are handled by the component rather than by the prerendered HTML.
    /// </summary>
    protected async Task<IPage> OpenAdminAsync(string path)
    {
        var page = await App.NewPageAsync(BlogAppFactory.AdminEmail);
        _pages.Add(page);

        var interactive = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        page.WebSocket += (_, socket) => socket.FrameReceived += (_, frame) =>
        {
            if (frame.Binary is { } bytes && Encoding.UTF8.GetString(bytes).Contains("JS.RenderBatch"))
            {
                interactive.TrySetResult();
            }
        };

        await page.GotoAsync(path);
        await interactive.Task.WaitAsync(TimeSpan.FromSeconds(15));
        // Let the browser finish applying the batch before the test acts on the page.
        await page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => resolve()))");
        return page;
    }
}
