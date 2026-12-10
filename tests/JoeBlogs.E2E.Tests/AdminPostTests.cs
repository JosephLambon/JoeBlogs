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
        var post = await App.CreatePostAsync("Work in progress", "Draft body.", published: false);
        var editor = await OpenAdminAsync($"/admin/posts/edit/{post.Id}");
        var save = editor.GetByRole(AriaRole.Button, new() { Name = "Update post" });
        var saved = editor.Locator(".jb-admin-saved");

        // Publish: saving keeps the admin on the editor.
        await Expect(editor.Locator("#post-title")).ToHaveValueAsync("Work in progress");
        await editor.GetByLabel("Publish immediately").CheckAsync();
        await save.ClickAsync();
        await Expect(saved).ToHaveTextAsync("All changes saved");
        await Expect(editor).ToHaveURLAsync(new Regex($"/admin/posts/edit/{post.Id}$"));
        (await OpenAsync("/blog/work-in-progress")).Response!.Status.Should().Be(200);

        // Retitle: the published URL must not change, and the editor already shows the frozen one.
        await editor.Locator("#post-title").FillAsync("Finished article");
        await editor.Locator("#post-title").BlurAsync();
        await Expect(editor.Locator(".jb-admin-slug")).ToHaveTextAsync("/blog/work-in-progress");
        await save.ClickAsync();
        await Expect(saved).ToHaveTextAsync("All changes saved");

        var (reader, response) = await OpenAsync("/blog/work-in-progress");
        response!.Status.Should().Be(200);
        await Expect(reader.Locator("h1.post-title")).ToHaveTextAsync("Finished article");
        (await OpenAsync("/blog/finished-article")).Response!.Status.Should().Be(404);

        // Unpublish: readers lose it again.
        await editor.GetByLabel("Publish immediately").UncheckAsync();
        await save.ClickAsync();
        await Expect(saved).ToHaveTextAsync("All changes saved");
        (await OpenAsync("/blog/work-in-progress")).Response!.Status.Should().Be(404);
        await reader.GotoAsync("/");
        await Expect(reader.Locator(".jb-title")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Edits_auto_save_without_clicking_save()
    {
        var post = await App.CreatePostAsync("Auto-saved", "First draft.", published: false);
        var editor = await OpenAdminAsync($"/admin/posts/edit/{post.Id}");

        await editor.Locator("#post-content").FillAsync("Second draft, never saved by hand.");
        await Expect(editor.Locator(".jb-admin-unsaved")).ToHaveTextAsync("Unsaved changes");

        // The editor auto-saves every five seconds.
        await Expect(editor.Locator(".jb-admin-saved")).ToHaveTextAsync("All changes saved", new() { Timeout = 15_000 });
        await editor.ReloadAsync();
        await Expect(editor.Locator("#post-content")).ToHaveValueAsync("Second draft, never saved by hand.");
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
