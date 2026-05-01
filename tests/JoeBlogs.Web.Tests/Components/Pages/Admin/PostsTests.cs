using Bunit;
using FluentAssertions;
using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Models;
using JoeBlogs.Core.Services;
using JoeBlogs.Web.Components.Pages.Admin;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

public class PostsTests : BunitContext
{
    private readonly Mock<IPostRepository> _postRepoMock;
    private readonly Mock<ITagRepository> _tagRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;

    public PostsTests()
    {
        _postRepoMock = new Mock<IPostRepository>();
        _tagRepoMock = new Mock<ITagRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        Services.AddScoped(_ => new PostService(
            _postRepoMock.Object,
            _tagRepoMock.Object,
            _unitOfWorkMock.Object));

        var authContext = this.AddAuthorization();
        authContext.SetAuthorized("admin@example.com");
    }

    [Fact]
    public void Posts_renders_heading()
    {
        _postRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Post>());

        var cut = Render<Posts>();

        cut.Find("h1").TextContent.Should().Be("Posts");
    }

    [Fact]
    public void Posts_renders_empty_state_when_no_posts()
    {
        _postRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Post>());

        var cut = Render<Posts>();

        cut.Markup.Should().Contain("No posts yet");
    }

    [Fact]
    public void Posts_renders_each_post_title()
    {
        _postRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Post>
        {
            CreatePost(1, "First Post", isPublished: true),
            CreatePost(2, "Second Post", isPublished: false)
        });

        var cut = Render<Posts>();

        cut.Markup.Should().Contain("First Post");
        cut.Markup.Should().Contain("Second Post");
    }

    [Fact]
    public void Posts_renders_published_and_draft_status()
    {
        _postRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Post>
        {
            CreatePost(1, "Live", isPublished: true),
            CreatePost(2, "WIP", isPublished: false)
        });

        var cut = Render<Posts>();

        cut.Markup.Should().Contain("Published");
        cut.Markup.Should().Contain("Draft");
    }

    [Fact]
    public void Posts_renders_a_delete_button_per_post()
    {
        _postRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Post>
        {
            CreatePost(1, "First", isPublished: true),
            CreatePost(2, "Second", isPublished: false)
        });

        var cut = Render<Posts>();

        cut.FindAll("button.jb-admin-delete").Should().HaveCount(2);
    }

    [Fact]
    public void Clicking_delete_shows_confirmation_for_that_row()
    {
        _postRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Post>
        {
            CreatePost(1, "First", isPublished: true)
        });

        var cut = Render<Posts>();
        cut.Find("button.jb-admin-delete").Click();

        cut.Markup.Should().Contain("Delete this post?");
        cut.Find("button.jb-admin-delete-confirm").Should().NotBeNull();
        cut.Find("button.jb-admin-delete-cancel").Should().NotBeNull();
    }

    [Fact]
    public void Cancelling_delete_hides_the_confirmation()
    {
        _postRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Post>
        {
            CreatePost(1, "First", isPublished: true)
        });

        var cut = Render<Posts>();
        cut.Find("button.jb-admin-delete").Click();
        cut.Find("button.jb-admin-delete-cancel").Click();

        cut.Markup.Should().NotContain("Delete this post?");
        cut.FindAll("button.jb-admin-delete-confirm").Should().BeEmpty();
    }

    [Fact]
    public void Confirming_delete_calls_the_service_and_removes_the_row()
    {
        var post = CreatePost(1, "Doomed", isPublished: true);
        _postRepoMock.SetupSequence(r => r.GetAllAsync())
            .ReturnsAsync(new List<Post> { post })
            .ReturnsAsync(new List<Post>());
        _postRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(post);
        _postRepoMock.Setup(r => r.DeleteAsync(post)).Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var cut = Render<Posts>();
        cut.Find("button.jb-admin-delete").Click();
        cut.Find("button.jb-admin-delete-confirm").Click();

        _postRepoMock.Verify(r => r.DeleteAsync(post), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
        cut.Markup.Should().NotContain("Doomed");
        cut.Markup.Should().Contain("No posts yet");
    }

    [Fact]
    public void Posts_renders_an_edit_link_per_post_pointing_to_the_edit_page()
    {
        _postRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Post>
        {
            CreatePost(1, "First", isPublished: true),
            CreatePost(2, "Second", isPublished: false)
        });

        var cut = Render<Posts>();

        var editLinks = cut.FindAll("a.jb-admin-edit").ToList();
        editLinks.Should().HaveCount(2);
        editLinks[0].GetAttribute("href").Should().Be("/admin/posts/edit/1");
        editLinks[1].GetAttribute("href").Should().Be("/admin/posts/edit/2");
    }

    [Fact]
    public void Posts_links_back_to_admin_dashboard()
    {
        _postRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Post>());

        var cut = Render<Posts>();

        var dashboardLink = cut.FindAll("a")
            .FirstOrDefault(a => a.GetAttribute("href") == "/admin/dashboard");
        dashboardLink.Should().NotBeNull();
    }

    private static Post CreatePost(int id, string title, bool isPublished)
    {
        var now = DateTime.UtcNow;
        return new Post
        {
            Id = id,
            Title = title,
            Slug = title.ToLowerInvariant().Replace(' ', '-'),
            Content = "content",
            IsPublished = isPublished,
            PublishedAt = isPublished ? now : null,
            CreatedAt = now,
            UpdatedAt = now
        };
    }
}
