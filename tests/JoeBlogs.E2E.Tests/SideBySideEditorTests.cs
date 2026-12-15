using FluentAssertions;
using JoeBlogs.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace JoeBlogs.E2E.Tests;

/// <summary>The post editor's side-by-side live preview.</summary>
public sealed class SideBySideEditorTests(BlogAppFixture app) : E2ETest(app)
{
    [Fact]
    public async Task Preview_sits_beside_the_markdown_follows_typing_and_the_modes_switch_views()
    {
        await App.CreatePostAsync("C# & Blazor notes", "Already taken.");
        var page = await OpenAdminAsync("/admin/posts/new");
        var content = page.Locator("#post-content");
        var preview = page.Locator(".jb-admin-preview");

        await page.Locator("#post-title").FillAsync("C# & Blazor notes");
        await content.PressSequentiallyAsync("## Live heading");

        await Expect(preview.Locator("h2")).ToHaveTextAsync("Live heading");
        await Expect(preview.Locator(".jb-admin-published-title")).ToHaveTextAsync("C# & Blazor notes");
        await Expect(page.Locator(".jb-admin-slug")).ToHaveTextAsync("/blog/csharp-blazor-notes-2", new() { Timeout = 10_000 });
        // The preview keeps the published page's spacing (not the generic preview paragraph margin).
        await Expect(preview.Locator(".jb-admin-published-meta")).ToHaveCSSAsync("margin-bottom", "28px");
        var editorBox = (await content.BoundingBoxAsync())!;
        var previewBox = (await preview.BoundingBoxAsync())!;
        previewBox.X.Should().BeGreaterThanOrEqualTo(editorBox.X + editorBox.Width, "Split puts the preview to the right of the editor");
        previewBox.Y.Should().BeApproximately(editorBox.Y, 1);
        var titleField = page.Locator(".jb-admin-field", new() { Has = page.Locator("#post-title") });
        (await titleField.BoundingBoxAsync())!.Width.Should().BeInRange(700, 760, "fields other than the content keep the 760px measure");
        (await page.Locator("#post-title").BoundingBoxAsync())!.Width.Should().BeGreaterThan(700, "the title input fills its field");
        (await page.Locator(".jb-admin-content-field").BoundingBoxAsync())!.Width.Should().BeGreaterThan(1000, "the content field spans the widened form");

        await page.GetByRole(AriaRole.Button, new() { Name = "Write" }).ClickAsync();
        await Expect(preview).ToHaveCountAsync(0);
        await page.GetByRole(AriaRole.Button, new() { Name = "Preview" }).ClickAsync();
        await Expect(content).ToHaveCountAsync(0);
        await Expect(preview.Locator("h2")).ToHaveTextAsync("Live heading");
        await page.GetByRole(AriaRole.Button, new() { Name = "Split" }).ClickAsync();
        await Expect(content).ToHaveValueAsync("## Live heading");
    }

    [Fact]
    public async Task Preview_headings_use_the_published_scale()
    {
        var page = await OpenAdminAsync("/admin/posts/new");
        var preview = page.Locator(".jb-admin-preview");

        await page.Locator("#post-title").FillAsync("Headings");
        await page.Locator("#post-content").FillAsync(HeadingScale.Markdown);

        await Expect(preview.Locator("h6")).ToHaveTextAsync("Six");
        await HeadingScale.ShouldStepDownBelowTitleAsync(
            preview.Locator(".jb-admin-published-title"), preview.Locator(".jb-admin-published-body"));
    }

    [Fact]
    public async Task A_markdown_image_wider_than_the_preview_shrinks_to_fit_it()
    {
        var page = await OpenAdminAsync("/admin/posts/new");
        await WideImage.ServeAsync(page);

        await page.Locator("#post-content").FillAsync(WideImage.Markdown);

        await WideImage.ShouldFitAsync(page.Locator(".jb-admin-preview .jb-admin-published-body"));
    }

    [Fact]
    public async Task Scrolling_the_markdown_scrolls_the_preview_until_sync_is_turned_off()
    {
        var page = await OpenAdminAsync("/admin/posts/new");
        var content = page.Locator("#post-content");
        var preview = page.Locator(".jb-admin-preview");
        var paragraphs = string.Join("\n\n", Enumerable.Range(1, 80).Select(i => $"Paragraph {i}."));
        await content.FillAsync(paragraphs);
        await Expect(preview).ToContainTextAsync("Paragraph 80.");

        await content.EvaluateAsync("el => el.scrollTop = el.scrollHeight");
        await page.WaitForFunctionAsync("() => document.querySelector('.jb-admin-preview').scrollTop > 0");

        await page.GetByLabel("Sync scroll").UncheckAsync();
        await Expect(page.Locator(".jb-admin-content-field")).ToHaveAttributeAsync("data-sync", "off");
        await content.EvaluateAsync("el => el.scrollTop = 0");
        // Scroll events are dispatched before the next frame's callbacks: by then sync would have run.
        await page.EvaluateAsync("() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))");
        (await preview.EvaluateAsync<double>("el => el.scrollTop")).Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task A_long_post_can_be_written_without_losing_the_connection()
    {
        var page = await OpenAdminAsync("/admin/posts/new");
        var paragraphs = string.Join("\n\n", Enumerable.Range(1, 900).Select(i => $"Paragraph {i} of a long post, written in Split view."));
        paragraphs.Length.Should().BeGreaterThan(40_000, "past SignalR's default 32 KB message limit");

        await page.Locator("#post-content").FillAsync(paragraphs);
        await page.Locator("#post-content").PressAsync("End");
        await page.Locator("#post-content").PressSequentiallyAsync(" The end.");

        await Expect(page.Locator(".jb-admin-preview")).ToContainTextAsync("Paragraph 900 of a long post, written in Split view. The end.");
    }
}
