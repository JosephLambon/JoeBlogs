using Bunit;
using FluentAssertions;
using JoeBlogs.Core.DTOs;
using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Models;
using JoeBlogs.Core.Services;
using JoeBlogs.Web.Components.Pages.Admin;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

public class NewPostTests : BunitContext
{
    private readonly Mock<IPostRepository> _postRepoMock;
    private readonly Mock<ITagRepository> _tagRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;

    public NewPostTests()
    {
        _postRepoMock = new Mock<IPostRepository>();
        _tagRepoMock = new Mock<ITagRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        Services.AddScoped(_ => new PostService(
            _postRepoMock.Object,
            _tagRepoMock.Object,
            _unitOfWorkMock.Object));

        Services.AddScoped(_ => new TagService(
            _tagRepoMock.Object,
            _unitOfWorkMock.Object));

        var authContext = this.AddAuthorization();
        authContext.SetAuthorized("admin@example.com");
    }

    [Fact]
    public void NewPost_renders_heading()
    {
        SetupTags();

        var cut = Render<NewPost>();

        cut.Find("h1").TextContent.Should().Be("New post");
    }

    [Fact]
    public void NewPost_renders_form_fields()
    {
        SetupTags();

        var cut = Render<NewPost>();

        cut.Find("#post-title").Should().NotBeNull();
        cut.Find("#post-content").Should().NotBeNull();
        cut.Find("button.jb-admin-submit").Should().NotBeNull();
    }

    [Fact]
    public void NewPost_does_not_render_post_type_select_or_summary_field()
    {
        SetupTags();

        var cut = Render<NewPost>();

        cut.FindAll("#post-type").Should().BeEmpty();
        cut.FindAll("#post-summary").Should().BeEmpty();
    }

    [Fact]
    public void NewPost_renders_display_in_full_checkbox()
    {
        SetupTags();

        var cut = Render<NewPost>();

        cut.FindAll(".jb-admin-toggle input[type=checkbox]").Should().HaveCountGreaterThanOrEqualTo(2);
        cut.Markup.Should().Contain("Display in full on the home page");
    }

    [Fact]
    public void NewPost_renders_write_preview_toggle_with_write_active_by_default()
    {
        SetupTags();

        var cut = Render<NewPost>();

        var writeButton = cut.Find("button.jb-admin-mode-write");
        var previewButton = cut.Find("button.jb-admin-mode-preview");

        writeButton.ClassList.Should().Contain("jb-admin-mode-active");
        previewButton.ClassList.Should().NotContain("jb-admin-mode-active");
        cut.FindAll("#post-content").Should().NotBeEmpty();
        cut.FindAll(".jb-admin-preview").Should().BeEmpty();
    }

    [Fact]
    public void Clicking_preview_button_hides_textarea_and_renders_markdown()
    {
        SetupTags();

        var cut = Render<NewPost>();
        cut.Find("#post-content").Change("**bold** and *italic*");
        cut.Find("button.jb-admin-mode-preview").Click();

        cut.FindAll("#post-content").Should().BeEmpty();
        var preview = cut.Find(".jb-admin-preview");
        preview.InnerHtml.Should().Contain("<strong>bold</strong>");
        preview.InnerHtml.Should().Contain("<em>italic</em>");
        cut.Find("button.jb-admin-mode-preview").ClassList.Should().Contain("jb-admin-mode-active");
        cut.Find("button.jb-admin-mode-write").ClassList.Should().NotContain("jb-admin-mode-active");
    }

    [Fact]
    public void Clicking_write_button_returns_to_textarea_with_content_preserved()
    {
        SetupTags();

        var cut = Render<NewPost>();
        cut.Find("#post-content").Change("Hello world");
        cut.Find("button.jb-admin-mode-preview").Click();
        cut.Find("button.jb-admin-mode-write").Click();

        var textarea = cut.Find("#post-content");
        textarea.GetAttribute("value").Should().Be("Hello world");
        cut.FindAll(".jb-admin-preview").Should().BeEmpty();
    }

    [Fact]
    public void Preview_with_empty_content_shows_placeholder()
    {
        SetupTags();

        var cut = Render<NewPost>();
        cut.Find("button.jb-admin-mode-preview").Click();

        cut.Find(".jb-admin-preview").TextContent.Should().Contain("Nothing to preview");
    }

    [Fact]
    public void Preview_and_Write_buttons_do_not_submit_the_form()
    {
        SetupTags();

        var cut = Render<NewPost>();
        cut.Find("#post-content").Change("Some body");
        cut.Find("button.jb-admin-mode-preview").Click();

        _postRepoMock.Verify(r => r.AddAsync(It.IsAny<Post>()), Times.Never);
    }

    [Fact]
    public void NewPost_renders_a_checkbox_per_tag()
    {
        SetupTags(
            new Tag { Id = 1, Name = "alpha", Slug = "alpha" },
            new Tag { Id = 2, Name = "beta", Slug = "beta" });

        var cut = Render<NewPost>();

        cut.FindAll(".jb-admin-tag-list input[type=checkbox]").Should().HaveCount(2);
        cut.Markup.Should().Contain("alpha");
        cut.Markup.Should().Contain("beta");
    }

    [Fact]
    public void NewPost_renders_empty_tags_state()
    {
        SetupTags();

        var cut = Render<NewPost>();

        cut.Markup.Should().Contain("No tags available");
    }

    [Fact]
    public void NewPost_links_back_to_posts_list()
    {
        SetupTags();

        var cut = Render<NewPost>();

        var backLink = cut.FindAll("a")
            .FirstOrDefault(a => a.GetAttribute("href") == "/admin/posts");
        backLink.Should().NotBeNull();
    }

    [Fact]
    public void Submitting_empty_form_shows_validation_and_does_not_call_service()
    {
        SetupTags();

        var cut = Render<NewPost>();
        cut.Find("form").Submit();

        cut.FindAll(".jb-admin-validation").Should().NotBeEmpty();
        _postRepoMock.Verify(r => r.AddAsync(It.IsAny<Post>()), Times.Never);
    }

    [Fact]
    public void Submitting_valid_form_calls_create_and_navigates_to_posts_list()
    {
        SetupTags();
        var addedPost = new Post
        {
            Id = 42,
            Title = "Hello",
            Slug = "hello",
            Content = "Body",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _postRepoMock.Setup(r => r.AddAsync(It.IsAny<Post>())).ReturnsAsync(addedPost);
        _postRepoMock.Setup(r => r.GetByIdAsync(42)).ReturnsAsync(addedPost);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var cut = Render<NewPost>();
        cut.Find("#post-title").Change("Hello");
        cut.Find("#post-content").Change("Body");
        cut.Find("form").Submit();

        _postRepoMock.Verify(r => r.AddAsync(It.Is<Post>(p =>
            p.Title == "Hello" && p.Content == "Body" && !p.IsPublished)), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);

        var nav = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        nav.Uri.Should().EndWith("/admin/posts");
    }

    [Fact]
    public void Submitting_with_publish_checked_creates_published_post()
    {
        SetupTags();
        var addedPost = new Post
        {
            Id = 1,
            Title = "Live",
            Slug = "live",
            Content = "Body",
            IsPublished = true,
            PublishedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _postRepoMock.Setup(r => r.AddAsync(It.IsAny<Post>())).ReturnsAsync(addedPost);
        _postRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(addedPost);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var cut = Render<NewPost>();
        cut.Find("#post-title").Change("Live");
        cut.Find("#post-content").Change("Body");
        // The 2nd .jb-admin-toggle is the publish toggle (1st is DisplayInFull)
        var toggles = cut.FindAll(".jb-admin-toggle input[type=checkbox]");
        toggles[1].Change(true);
        cut.Find("form").Submit();

        _postRepoMock.Verify(r => r.AddAsync(It.Is<Post>(p =>
            p.IsPublished && p.PublishedAt != null)), Times.Once);
    }

    [Fact]
    public void Submitting_with_DisplayInFull_checked_creates_post_with_DisplayInFull_true()
    {
        SetupTags();
        var addedPost = new Post
        {
            Id = 1,
            Title = "Override",
            Slug = "override",
            Content = "Body",
            DisplayInFull = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _postRepoMock.Setup(r => r.AddAsync(It.IsAny<Post>())).ReturnsAsync(addedPost);
        _postRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(addedPost);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var cut = Render<NewPost>();
        cut.Find("#post-title").Change("Override");
        cut.Find("#post-content").Change("Body");
        // First .jb-admin-toggle checkbox is DisplayInFull
        var toggles = cut.FindAll(".jb-admin-toggle input[type=checkbox]");
        toggles[0].Change(true);
        cut.Find("form").Submit();

        _postRepoMock.Verify(r => r.AddAsync(It.Is<Post>(p =>
            p.DisplayInFull == true)), Times.Once);
    }

    [Fact]
    public void Selecting_a_tag_includes_it_in_the_created_post()
    {
        var tag = new Tag { Id = 7, Name = "blazor", Slug = "blazor" };
        SetupTags(tag);
        _tagRepoMock.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(tag);
        var addedPost = new Post
        {
            Id = 1,
            Title = "T",
            Slug = "t",
            Content = "C",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _postRepoMock.Setup(r => r.AddAsync(It.IsAny<Post>())).ReturnsAsync(addedPost);
        _postRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(addedPost);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var cut = Render<NewPost>();
        cut.Find("#post-title").Change("T");
        cut.Find("#post-content").Change("C");
        cut.Find(".jb-admin-tag-list input[type=checkbox]").Change(true);
        cut.Find("form").Submit();

        _postRepoMock.Verify(r => r.AddAsync(It.Is<Post>(p =>
            p.PostTags.Any(pt => pt.TagId == 7))), Times.Once);
    }

    private void SetupTags(params Tag[] tags)
    {
        _tagRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(tags.ToList());
    }
}
