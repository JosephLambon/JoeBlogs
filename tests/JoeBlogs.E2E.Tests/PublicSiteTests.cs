using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using JoeBlogs.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace JoeBlogs.E2E.Tests;

/// <summary>The reader-facing site: statically rendered pages over real data.</summary>
public sealed class PublicSiteTests(BlogAppFixture app) : E2ETest(app)
{
    [Fact]
    public async Task Home_lists_published_posts_grouped_by_day_newest_first_and_hides_drafts()
    {
        var olderDay = App.Clock.GetUtcNow();
        await App.CreatePostAsync("Older day post", "Written first.");
        App.Clock.Advance(TimeSpan.FromDays(1));
        var newerDay = App.Clock.GetUtcNow();
        await App.CreatePostAsync("Newer post A", "Same day, earlier.");
        await App.CreatePostAsync("Newer post B", "Same day, later.");
        await App.CreatePostAsync("Secret draft", "Not ready.", published: false);

        var (page, _) = await OpenAsync("/");

        var days = page.Locator("section.jb-day");
        await Expect(days).ToHaveCountAsync(2);
        await Expect(days.Nth(0).Locator(".jb-title")).ToHaveTextAsync(["Newer post B", "Newer post A"]);
        await Expect(days.Nth(1).Locator(".jb-title")).ToHaveTextAsync(["Older day post"]);
        await Expect(days.Nth(0).Locator(".jb-dateline").First).ToContainTextAsync(DateLineDay(newerDay));
        await Expect(days.Nth(1).Locator(".jb-dateline")).ToContainTextAsync(DateLineDay(olderDay));
        await Expect(page.Locator(".jb-day-heading")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Home_rules_off_each_later_day_and_drop_caps_only_the_first_post_of_a_day()
    {
        await App.CreatePostAsync("Older day post", "Older first paragraph.");
        App.Clock.Advance(TimeSpan.FromDays(1));
        await App.CreatePostAsync("Newer post A", "Same day, earlier.");
        await App.CreatePostAsync("Newer post B", "Same day, later.");

        var (page, _) = await OpenAsync("/");

        var days = page.Locator("section.jb-day");
        await Expect(days).ToHaveCountAsync(2);
        (await TopBorderAsync(days.Nth(0))).Should().Be("0px");
        (await TopBorderAsync(days.Nth(1))).Should().Be("2px");

        var cards = page.Locator("article");
        (await DropCapFloatAsync(cards.Nth(0))).Should().Be("left", "Newer post B opens its day");
        (await DropCapFloatAsync(cards.Nth(1))).Should().Be("none", "Newer post A is not first in its day");
        (await DropCapFloatAsync(cards.Nth(2))).Should().Be("left", "Older day post opens its day");
    }

    private static Task<string> TopBorderAsync(ILocator day) =>
        day.EvaluateAsync<string>("e => getComputedStyle(e).borderTopWidth");

    private static Task<string> DropCapFloatAsync(ILocator card) =>
        card.Locator(".jb-prose > p").First.EvaluateAsync<string>("p => getComputedStyle(p, '::first-letter').float");

    [Fact]
    public async Task Long_post_is_truncated_on_home_with_read_more_unless_displayed_in_full()
    {
        await App.CreatePostAsync("Truncated post", LongContent("TRUNCATED"));
        await App.CreatePostAsync("Full post", LongContent("FULL"), displayInFull: true);

        var (page, _) = await OpenAsync("/");

        var truncated = page.Locator("article", new() { Has = page.GetByRole(AriaRole.Link, new() { Name = "Truncated post" }) });
        await Expect(truncated).ToContainTextAsync("TRUNCATED-START");
        await Expect(truncated).Not.ToContainTextAsync("TRUNCATED-END");
        await Expect(truncated).ToContainTextAsync("…");

        var full = page.Locator("article", new() { Has = page.GetByRole(AriaRole.Link, new() { Name = "Full post" }) });
        await Expect(full).ToContainTextAsync("FULL-END");
        await Expect(full.GetByRole(AriaRole.Link, new() { Name = "Read more →" })).ToHaveCountAsync(0);

        await truncated.GetByRole(AriaRole.Link, new() { Name = "Read more →" }).ClickAsync();

        await Expect(page).ToHaveURLAsync(new Regex("/blog/truncated-post$"));
        await Expect(page.Locator(".post-body")).ToContainTextAsync("TRUNCATED-END");
    }

    [Fact]
    public async Task Post_page_renders_markdown_tags_and_links_to_older_and_newer_posts()
    {
        var tag = await App.CreateTagAsync("Dotnet");
        await App.CreatePostAsync("First post", "The first.");
        await App.CreatePostAsync("Middle post", "## A subheading\n\nSome **bold** words.", tags: tag);
        await App.CreatePostAsync("Last post", "The last.");

        var (page, _) = await OpenAsync("/blog/middle-post");

        await Expect(page).ToHaveTitleAsync("Middle post — Joe Lambon's Blog");
        await Expect(page.Locator("h1.post-title")).ToHaveTextAsync("Middle post");
        await Expect(page.Locator(".post-body h2")).ToHaveTextAsync("A subheading");
        await Expect(page.Locator(".post-body strong")).ToHaveTextAsync("bold");
        await Expect(page.Locator(".post-tagrow").GetByRole(AriaRole.Link, new() { Name = "Dotnet" }))
            .ToHaveAttributeAsync("href", "/tag/dotnet");
        await Expect(page.Locator(".post-nav-next")).ToContainTextAsync("Last post");

        await page.Locator(".post-nav-prev").ClickAsync();

        await Expect(page).ToHaveURLAsync(new Regex("/blog/first-post$"));
        await Expect(page.Locator("h1.post-title")).ToHaveTextAsync("First post");
        await Expect(page.Locator(".post-nav-prev")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("/blog/no-such-post")]
    [InlineData("/blog/unpublished-draft")]
    [InlineData("/tag/no-such-tag")]
    public async Task Missing_post_draft_and_unknown_tag_return_404(string path)
    {
        await App.CreatePostAsync("Unpublished draft", "Not ready.", published: false);

        var (page, response) = await OpenAsync(path);

        response!.Status.Should().Be(404);
        await Expect(page.Locator("h1")).ToHaveTextAsync("404 — not found");
        await Expect(page.Locator("main")).Not.ToContainTextAsync("Not ready.");
    }

    [Fact]
    public async Task Clicking_a_tag_shows_only_published_posts_with_that_tag()
    {
        var dotnet = await App.CreateTagAsync("Dotnet");
        var cooking = await App.CreateTagAsync("Cooking");
        await App.CreatePostAsync("Blazor tips", "Render modes.", tags: dotnet);
        await App.CreatePostAsync("Pasta night", "Boil water.", tags: cooking);
        await App.CreatePostAsync("Dotnet draft", "Not ready.", published: false, tags: dotnet);

        var (page, _) = await OpenAsync("/");
        var blazorCard = page.Locator("article", new() { Has = page.GetByRole(AriaRole.Link, new() { Name = "Blazor tips" }) });
        await blazorCard.GetByRole(AriaRole.Link, new() { Name = "Dotnet" }).ClickAsync();

        await Expect(page).ToHaveURLAsync(new Regex("/tag/dotnet$"));
        await Expect(page.Locator(".tag-active-name")).ToHaveTextAsync("Dotnet");
        await Expect(page.Locator(".tag-count")).ToHaveTextAsync("1 post");
        await Expect(page.Locator(".jb-title")).ToHaveTextAsync(["Blazor tips"]);
    }

    [Fact]
    public async Task Tag_cloud_lists_only_tags_with_published_posts_and_their_counts()
    {
        var dotnet = await App.CreateTagAsync("Dotnet");
        var cooking = await App.CreateTagAsync("Cooking");
        await App.CreateTagAsync("Unused");
        var draftsOnly = await App.CreateTagAsync("Drafts only");
        await App.CreatePostAsync("One", "1", tags: dotnet);
        await App.CreatePostAsync("Two", "2", tags: [dotnet, cooking]);
        await App.CreatePostAsync("Draft", "3", published: false, tags: draftsOnly);

        var (page, _) = await OpenAsync("/tags");

        var links = page.Locator(".tags-cloud .jb-tag-link");
        await Expect(links).ToHaveCountAsync(2);
        await Expect(links.Filter(new() { HasText = "Dotnet" }).Locator(".jb-tag-count")).ToHaveTextAsync("2");
        await Expect(links.Filter(new() { HasText = "Cooking" }).Locator(".jb-tag-count")).ToHaveTextAsync("1");

        await links.Filter(new() { HasText = "Cooking" }).ClickAsync();

        await Expect(page).ToHaveURLAsync(new Regex("/tag/cooking$"));
        await Expect(page.Locator(".jb-title")).ToHaveTextAsync(["Two"]);
    }

    [Fact]
    public async Task Header_links_reach_the_tags_and_contact_pages()
    {
        var (page, _) = await OpenAsync("/");

        await page.Locator(".jb-subhead").GetByRole(AriaRole.Link, new() { Name = "contact" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/contact$"));
        await Expect(page.Locator(".card .lines").GetByRole(AriaRole.Link).First)
            .ToHaveAttributeAsync("href", new Regex("^mailto:"));

        await page.Locator(".jb-subhead").GetByRole(AriaRole.Link, new() { Name = "tags" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/tags$"));
        await Expect(page.Locator("h1")).ToHaveTextAsync("tags");
    }

    [Theory]
    [InlineData(1280, true)]
    [InlineData(375, false)]
    public async Task Sidebar_shows_beside_posts_on_desktop_and_is_hidden_on_mobile(int width, bool sidebarVisible)
    {
        var tag = await App.CreateTagAsync("Dotnet");
        await App.CreatePostAsync("A post", "Body.", tags: tag);
        var page = await NewPageAsync();
        await page.SetViewportSizeAsync(width, 800);

        await page.GotoAsync("/");

        await Expect(page.Locator(".jb-title")).ToHaveTextAsync(["A post"]);
        if (sidebarVisible)
        {
            await Expect(page.Locator(".jb-sidebar")).ToBeVisibleAsync();
            var main = await page.Locator("main").BoundingBoxAsync();
            var sidebar = await page.Locator(".jb-sidebar").BoundingBoxAsync();
            sidebar!.X.Should().BeGreaterThanOrEqualTo(main!.X + main.Width, "the sidebar sits to the right of the posts");
        }
        else
        {
            await Expect(page.Locator(".jb-sidebar")).ToBeHiddenAsync();
        }
    }

    [Theory]
    [InlineData("/blog/headings", 1280)]
    [InlineData("/blog/headings", 375)]
    [InlineData("/", 1280)]
    public async Task Markdown_headings_step_down_visibly_and_stay_below_the_post_title(string path, int width)
    {
        await App.CreatePostAsync("Headings", HeadingScale.Markdown);
        var page = await NewPageAsync();
        await page.SetViewportSizeAsync(width, 800);

        await page.GotoAsync(path);

        var article = page.Locator("article");
        await HeadingScale.ShouldStepDownBelowTitleAsync(
            article.Locator(".post-title, .jb-title"), article.Locator(".post-body, .jb-body"));
    }

    [Theory]
    [InlineData("/blog/diagram", 1280)]
    [InlineData("/blog/diagram", 375)]
    [InlineData("/", 1280)]
    [InlineData("/", 375)]
    public async Task A_markdown_image_wider_than_the_column_shrinks_to_fit_it(string path, int width)
    {
        await App.CreatePostAsync("Diagram", WideImage.Markdown);
        var page = await NewPageAsync();
        await WideImage.ServeAsync(page);
        await page.SetViewportSizeAsync(width, 800);

        await page.GotoAsync(path);

        await WideImage.ShouldFitAsync(page.Locator("article").Locator(".post-body, .jb-body"));
    }

    [Fact]
    public async Task Hostile_markdown_is_neutralised_and_safe_embeds_kept_on_the_home_and_post_pages()
    {
        await App.CreatePostAsync("Hostile post", """
            <script>window.__xss = 'script'</script>

            <img src="/missing.png" onerror="window.__xss = 'onerror'">

            [click me](javascript:window.__xss='link')

            <iframe src="https://evil.example/frame"></iframe>

            <iframe src="https://www.youtube.com/embed/dQw4w9WgXcQ" allowfullscreen></iframe>

            Still **renders** the safe parts.
            """);

        foreach (var path in new[] { "/", "/blog/hostile-post" })
        {
            var (page, _) = await OpenAsync(path);

            await Expect(page.Locator("article strong")).ToHaveTextAsync("renders");
            await page.Locator("article").GetByText("click me").ClickAsync();
            (await page.EvaluateAsync<string?>("() => window.__xss ?? null")).Should().BeNull(path);
            await Expect(page.Locator("article script")).ToHaveCountAsync(0);
            await Expect(page.Locator("article [onerror]")).ToHaveCountAsync(0);
            await Expect(page.Locator("article iframe")).ToHaveCountAsync(1);
            await Expect(page.Locator("article iframe")).ToHaveAttributeAsync("src", "https://www.youtube.com/embed/dQw4w9WgXcQ");
        }
    }

    [Fact]
    public async Task Public_pages_are_static_and_never_open_a_SignalR_circuit()
    {
        var tag = await App.CreateTagAsync("Dotnet");
        await App.CreatePostAsync("A post", "Body.", tags: tag);
        var page = await NewPageAsync();
        var sockets = new List<string>();
        page.WebSocket += (_, socket) => sockets.Add(socket.Url);

        foreach (var path in new[] { "/", "/blog/a-post", "/tag/dotnet", "/tags", "/contact" })
        {
            var response = await page.GotoAsync(path);
            // An interactive Server component is emitted with this marker; blazor.web.js
            // opens a circuit for each one it finds.
            (await response!.TextAsync()).Should().NotContain(InteractiveServerMarker, path);
            await Expect(page.Locator("main")).ToBeVisibleAsync();
        }

        sockets.Should().BeEmpty();

        // Control: the marker is what an interactive page really emits, so the check above can fail.
        var admin = await NewPageAsync(BlogAppFactory.AdminEmail);
        var adminHtml = await (await admin.APIRequest.GetAsync("/admin/posts")).TextAsync();
        adminHtml.Should().Contain(InteractiveServerMarker);
    }

    private const string InteractiveServerMarker = "<!--Blazor:{\"type\":\"server\"";

    /// <summary>The weekday and day of month that open a card's date line, e.g. "Friday 11".</summary>
    private static string DateLineDay(DateTimeOffset utc) =>
        utc.UtcDateTime.ToString("dddd d", CultureInfo.CurrentCulture);

    /// <summary>Content well over the 2,000-character threshold with markers at each end.</summary>
    private static string LongContent(string marker)
    {
        var body = new StringBuilder($"{marker}-START opens the post.\n\n");
        while (body.Length < 3000)
        {
            body.Append("Lorem ipsum dolor sit amet, consectetur adipiscing elit. ");
        }

        return body.Append($"\n\n{marker}-END closes it.").ToString();
    }
}
