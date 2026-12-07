using System.Text.RegularExpressions;
using FluentAssertions;
using JoeBlogs.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace JoeBlogs.E2E.Tests;

/// <summary>Writing, publishing and deleting posts through the admin UI, checked on the public site.</summary>
public sealed class AdminPostTests(BlogAppFixture app) : E2ETest(app)
{
    [Fact]
    public async Task Admin_writes_and_publishes_a_tagged_post_that_readers_can_then_see()
    {
        await App.CreateTagAsync("Dotnet");
        await App.CreateTagAsync("Cooking");
        var page = await OpenAdminAsync("/admin/dashboard");
        await WaitForInteractiveAsync(page, () => page.GetByRole(AriaRole.Link, new() { Name = "Manage posts" }).ClickAsync());
        await WaitForInteractiveAsync(page, () => page.GetByRole(AriaRole.Link, new() { Name = "+ New post" }).ClickAsync());
        await Expect(page).ToHaveURLAsync(new Regex("/admin/posts/new$"));

        await page.Locator("#post-title").FillAsync("My first E2E post");
        await page.Locator("#post-content").FillAsync("Hello from **Playwright**.");
        await page.GetByLabel("Dotnet").CheckAsync();
        await page.GetByLabel("Publish immediately").CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Save post" }).ClickAsync();

        await Expect(page).ToHaveURLAsync(new Regex("/admin/posts$"));
        var row = page.Locator("tr", new() { HasText = "My first E2E post" });
        await Expect(row).ToContainTextAsync("Published");

        var (reader, response) = await OpenAsync("/blog/my-first-e2e-post");
        response!.Status.Should().Be(200);
        await Expect(reader.Locator("h1.post-title")).ToHaveTextAsync("My first E2E post");
        await Expect(reader.Locator(".post-body strong")).ToHaveTextAsync("Playwright");
        await Expect(reader.Locator(".post-tagrow .jb-tag")).ToHaveTextAsync(["Dotnet"]);
        await reader.GotoAsync("/");
        await Expect(reader.Locator(".jb-title")).ToHaveTextAsync(["My first E2E post"]);
    }

    [Fact]
    public async Task Saving_an_empty_post_shows_validation_errors_and_saves_nothing()
    {
        var page = await OpenAdminAsync("/admin/posts/new");

        await page.GetByRole(AriaRole.Button, new() { Name = "Save post" }).ClickAsync();

        await Expect(page.GetByText("Title is required.")).ToBeVisibleAsync();
        await Expect(page.GetByText("Content is required.")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/admin/posts/new$"));

        var list = await OpenAdminAsync("/admin/posts");
        await Expect(list.GetByText("No posts yet.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Preview_renders_the_markdown_being_written()
    {
        var page = await OpenAdminAsync("/admin/posts/new");

        // The form keeps its 760px measure (scoped CSS has to reach EditForm's <form> via ::deep).
        (await page.Locator("form").BoundingBoxAsync())!.Width.Should().BeLessThanOrEqualTo(760);
        await page.Locator("#post-content").FillAsync("## Preview heading\n\nA [link](https://example.com).");
        await page.GetByRole(AriaRole.Button, new() { Name = "Preview" }).ClickAsync();

        var preview = page.Locator(".jb-admin-preview");
        await Expect(preview.Locator("h2")).ToHaveTextAsync("Preview heading");
        await Expect(preview.GetByRole(AriaRole.Link, new() { Name = "link" }))
            .ToHaveAttributeAsync("href", "https://example.com");

        await page.GetByRole(AriaRole.Button, new() { Name = "Write" }).ClickAsync();
        await Expect(page.Locator("#post-content")).ToHaveValueAsync("## Preview heading\n\nA [link](https://example.com).");
    }

    [Fact]
    public async Task Draft_goes_live_when_published_keeps_its_url_when_retitled_and_goes_when_unpublished()
    {
        await App.CreatePostAsync("Work in progress", "Draft body.", published: false);
        var editor = await OpenAdminAsync("/admin/posts");
        var row = editor.Locator("tr", new() { HasText = "Work in progress" });
        await Expect(row).ToContainTextAsync("Draft");

        // Publish, via the list's Edit link.
        await WaitForInteractiveAsync(editor, () => row.GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync());
        await Expect(editor.Locator("#post-title")).ToHaveValueAsync("Work in progress");
        await editor.GetByLabel("Publish immediately").CheckAsync();
        await editor.GetByRole(AriaRole.Button, new() { Name = "Update post" }).ClickAsync();
        await Expect(editor).ToHaveURLAsync(new Regex("/admin/posts$"));
        await Expect(row).ToContainTextAsync("Published");
        (await OpenAsync("/blog/work-in-progress")).Response!.Status.Should().Be(200);

        // Retitle: the published URL must not change.
        await WaitForInteractiveAsync(editor, () => row.GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync());
        await editor.Locator("#post-title").FillAsync("Finished article");
        await editor.GetByRole(AriaRole.Button, new() { Name = "Update post" }).ClickAsync();
        await Expect(editor).ToHaveURLAsync(new Regex("/admin/posts$"));

        var (reader, response) = await OpenAsync("/blog/work-in-progress");
        response!.Status.Should().Be(200);
        await Expect(reader.Locator("h1.post-title")).ToHaveTextAsync("Finished article");
        (await OpenAsync("/blog/finished-article")).Response!.Status.Should().Be(404);

        // Unpublish: readers lose it again.
        row = editor.Locator("tr", new() { HasText = "Finished article" });
        await WaitForInteractiveAsync(editor, () => row.GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync());
        await editor.GetByLabel("Publish immediately").UncheckAsync();
        await editor.GetByRole(AriaRole.Button, new() { Name = "Update post" }).ClickAsync();
        await Expect(row).ToContainTextAsync("Draft");
        (await OpenAsync("/blog/work-in-progress")).Response!.Status.Should().Be(404);
        await reader.GotoAsync("/");
        await Expect(reader.Locator(".jb-title")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Deleting_a_post_after_confirming_removes_it_from_the_site()
    {
        await App.CreatePostAsync("Keep me", "Stays.");
        await App.CreatePostAsync("Delete me", "Goes.");
        var page = await OpenAdminAsync("/admin/posts");

        var row = page.Locator("tr", new() { HasText = "Delete me" });
        await row.GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();
        await Expect(row).ToContainTextAsync("Delete this post?");
        await row.GetByRole(AriaRole.Button, new() { Name = "Confirm" }).ClickAsync();

        await Expect(page.Locator("tr", new() { HasText = "Delete me" })).ToHaveCountAsync(0);
        await Expect(page.Locator("tr", new() { HasText = "Keep me" })).ToHaveCountAsync(1);
        (await OpenAsync("/blog/delete-me")).Response!.Status.Should().Be(404);
    }
}
