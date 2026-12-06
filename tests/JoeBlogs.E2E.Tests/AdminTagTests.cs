using JoeBlogs.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace JoeBlogs.E2E.Tests;

/// <summary>Managing tags through the admin UI.</summary>
public sealed class AdminTagTests(BlogAppFixture app) : E2ETest(app)
{
    [Fact]
    public async Task Admin_adds_a_tag_and_a_name_with_the_same_slug_is_rejected()
    {
        var page = await OpenAdminAsync("/admin/tags");
        var name = page.Locator("#tag-name");
        var add = page.GetByRole(AriaRole.Button, new() { Name = "Add" });

        await name.FillAsync("C#");
        await add.ClickAsync();

        var row = page.Locator(".jb-admin-tags tbody tr");
        await Expect(row).ToHaveCountAsync(1);
        await Expect(row.Locator("td").Nth(0)).ToHaveTextAsync("C#");
        await Expect(row.Locator("td").Nth(1)).ToHaveTextAsync("csharp");
        await Expect(name).ToHaveValueAsync("");

        await name.FillAsync("c#");
        await add.ClickAsync();

        await Expect(page.GetByText("A tag with this name already exists.")).ToBeVisibleAsync();
        await Expect(row).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task Deleting_a_tag_after_confirming_removes_it_from_its_posts()
    {
        var tag = await App.CreateTagAsync("Obsolete");
        await App.CreatePostAsync("Tagged post", "Body.", tags: tag);
        var page = await OpenAdminAsync("/admin/tags");

        var row = page.Locator("tr", new() { HasText = "Obsolete" });
        await Expect(row.Locator("td").Nth(2)).ToHaveTextAsync("1");
        await row.GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();
        await row.GetByRole(AriaRole.Button, new() { Name = "Confirm" }).ClickAsync();

        await Expect(page.GetByText("No tags yet.")).ToBeVisibleAsync();
        var (reader, _) = await OpenAsync("/blog/tagged-post");
        await Expect(reader.Locator("h1.post-title")).ToHaveTextAsync("Tagged post");
        await Expect(reader.Locator(".post-tagrow")).ToHaveCountAsync(0);
    }
}
