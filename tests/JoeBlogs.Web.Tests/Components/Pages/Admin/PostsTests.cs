using Bunit;
using FluentAssertions;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Web.Components.Pages.Admin;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

public class PostsTests : AdminPageTestContext
{
    private void SetupPosts(params PostSummaryDto[] posts) =>
        PostService.Setup(s => s.GetAllPostsAsync()).ReturnsAsync(posts);

    private static PostSummaryDto Post(int id, string title, bool published) => new()
    {
        Id = id,
        Title = title,
        Slug = title.ToLowerInvariant(),
        PostType = PostType.Short,
        IsPublished = published,
        PublishedAt = published ? new DateTime(2026, 1, 2) : null
    };

    [Fact]
    public void Posts_renders_heading_and_empty_state()
    {
        SetupPosts();

        var cut = Render<Posts>();

        cut.Find("h1").TextContent.Should().Be("Posts");
        cut.Markup.Should().Contain("No posts yet");
    }

    [Fact]
    public void Posts_renders_each_post_with_status()
    {
        SetupPosts(Post(1, "Live", true), Post(2, "Draft", false));

        var cut = Render<Posts>();

        cut.Markup.Should().Contain("Live").And.Contain("Draft");
        cut.FindAll(".jb-admin-badge-published").Should().HaveCount(1);
        cut.FindAll(".jb-admin-badge-draft").Should().HaveCount(1);
    }

    [Fact]
    public void Posts_renders_edit_link_and_delete_button_per_post()
    {
        SetupPosts(Post(1, "A", true), Post(2, "B", false));

        var cut = Render<Posts>();

        cut.FindAll("a.jb-admin-edit").Select(a => a.GetAttribute("href"))
            .Should().Equal("/admin/posts/edit/1", "/admin/posts/edit/2");
        cut.FindAll("button.jb-admin-delete").Should().HaveCount(2);
    }

    [Fact]
    public void Clicking_delete_then_cancel_toggles_confirmation()
    {
        SetupPosts(Post(1, "A", true));

        var cut = Render<Posts>();
        cut.Find("button.jb-admin-delete").Click();
        cut.FindAll("button.jb-admin-delete-confirm").Should().ContainSingle();

        cut.Find("button.jb-admin-delete-cancel").Click();
        cut.FindAll("button.jb-admin-delete-confirm").Should().BeEmpty();
    }

    [Fact]
    public void Confirming_delete_calls_the_service_and_reloads()
    {
        SetupPosts(Post(1, "A", true));
        PostService.Setup(s => s.DeletePostAsync(1)).ReturnsAsync(true)
            .Callback(() => SetupPosts());

        var cut = Render<Posts>();
        cut.Find("button.jb-admin-delete").Click();
        cut.Find("button.jb-admin-delete-confirm").Click();

        PostService.Verify(s => s.DeletePostAsync(1), Times.Once);
        cut.Markup.Should().Contain("No posts yet");
    }

    [Fact]
    public void Posts_links_back_to_admin_dashboard()
    {
        SetupPosts();

        Render<Posts>().FindAll("a").Should().Contain(a => a.GetAttribute("href") == "/admin/dashboard");
    }

    [Fact]
    public void Failed_delete_shows_generic_message_and_keeps_page_working()
    {
        SetupPosts(Post(1, "Live", true));
        PostService.Setup(s => s.DeletePostAsync(1)).ThrowsAsync(new InvalidOperationException("db host secret-detail"));

        var cut = Render<Posts>();
        cut.Find("button.jb-admin-delete").Click();
        cut.Find("button.jb-admin-delete-confirm").Click();

        cut.Markup.Should().Contain("Could not delete");
        cut.Markup.Should().NotContain("secret-detail");
        cut.Find("button.jb-admin-delete").Should().NotBeNull();
    }
}
