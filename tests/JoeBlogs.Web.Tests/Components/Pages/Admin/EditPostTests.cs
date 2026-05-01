using Bunit;
using FluentAssertions;
using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Models;
using JoeBlogs.Core.Services;
using JoeBlogs.Web.Components.Pages.Admin;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

public class EditPostTests : BunitContext
{
    private readonly Mock<IPostRepository> _postRepoMock;
    private readonly Mock<ITagRepository> _tagRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;

    public EditPostTests()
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
    public void EditPost_renders_heading()
    {
        SetupPost(new Post { Id = 1, Title = "T", Content = "C", Slug = "t" });
        SetupTags();

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 1));

        cut.Find("h1").TextContent.Should().Be("Edit post");
    }

    [Fact]
    public void EditPost_pre_populates_title_and_content_from_existing_post()
    {
        SetupPost(new Post
        {
            Id = 5,
            Title = "Existing title",
            Slug = "existing-title",
            Content = "Existing body",
            DisplayInFull = false,
            IsPublished = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            PublishedAt = DateTime.UtcNow
        });
        SetupTags();

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 5));

        cut.Find("#post-title").GetAttribute("value").Should().Be("Existing title");
        cut.Find("#post-content").GetAttribute("value").Should().Be("Existing body");
    }

    [Fact]
    public void EditPost_pre_populates_publish_toggle_when_post_is_published()
    {
        SetupPost(new Post
        {
            Id = 1,
            Title = "T",
            Content = "C",
            Slug = "t",
            IsPublished = true,
            PublishedAt = DateTime.UtcNow
        });
        SetupTags();

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 1));

        var toggles = cut.FindAll(".jb-admin-toggle input[type=checkbox]");
        toggles.Should().HaveCountGreaterThanOrEqualTo(2);
        // [0] = DisplayInFull, [1] = IsPublished
        toggles[1].HasAttribute("checked").Should().BeTrue();
    }

    [Fact]
    public void EditPost_pre_populates_display_in_full_toggle()
    {
        SetupPost(new Post
        {
            Id = 1,
            Title = "T",
            Content = "C",
            Slug = "t",
            DisplayInFull = true
        });
        SetupTags();

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 1));

        var toggles = cut.FindAll(".jb-admin-toggle input[type=checkbox]");
        toggles[0].HasAttribute("checked").Should().BeTrue();
    }

    [Fact]
    public void EditPost_pre_checks_tags_already_associated_with_the_post()
    {
        var tagA = new Tag { Id = 1, Name = "alpha", Slug = "alpha" };
        var tagB = new Tag { Id = 2, Name = "beta", Slug = "beta" };
        var post = new Post
        {
            Id = 9,
            Title = "T",
            Content = "C",
            Slug = "t"
        };
        post.PostTags.Add(new PostTag { PostId = 9, TagId = 1, Tag = tagA });
        SetupPost(post);
        SetupTags(tagA, tagB);

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 9));

        var checkboxes = cut.FindAll(".jb-admin-tag-list input[type=checkbox]");
        checkboxes.Should().HaveCount(2);
        checkboxes[0].HasAttribute("checked").Should().BeTrue();
        checkboxes[1].HasAttribute("checked").Should().BeFalse();
    }

    [Fact]
    public void EditPost_shows_not_found_when_post_does_not_exist()
    {
        _postRepoMock.Setup(r => r.GetByIdAsync(404)).ReturnsAsync((Post?)null);
        SetupTags();

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 404));

        cut.Markup.Should().Contain("Post not found");
        cut.FindAll("form").Should().BeEmpty();
    }

    [Fact]
    public void EditPost_renders_update_submit_label()
    {
        SetupPost(new Post { Id = 1, Title = "T", Content = "C", Slug = "t" });
        SetupTags();

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 1));

        cut.Find("button.jb-admin-submit").TextContent.Trim().Should().Be("Update post");
    }

    [Fact]
    public void Submitting_edited_form_calls_update_and_navigates_to_posts_list()
    {
        var existing = new Post
        {
            Id = 7,
            Title = "Old",
            Slug = "old",
            Content = "Old body",
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
        SetupPost(existing);
        SetupTags();
        _postRepoMock.Setup(r => r.UpdateAsync(It.IsAny<Post>())).Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 7));
        cut.Find("#post-title").Change("New title");
        cut.Find("#post-content").Change("New body");
        cut.Find("form").Submit();

        _postRepoMock.Verify(r => r.UpdateAsync(It.Is<Post>(p =>
            p.Id == 7 && p.Title == "New title" && p.Content == "New body")), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);

        var nav = Services.GetRequiredService<NavigationManager>();
        nav.Uri.Should().EndWith("/admin/posts");
    }

    [Fact]
    public void Submitting_invalid_form_shows_validation_and_does_not_call_update()
    {
        SetupPost(new Post { Id = 1, Title = "T", Content = "C", Slug = "t" });
        SetupTags();

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 1));
        cut.Find("#post-title").Change("");
        cut.Find("#post-content").Change("");
        cut.Find("form").Submit();

        cut.FindAll(".jb-admin-validation").Should().NotBeEmpty();
        _postRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Post>()), Times.Never);
    }

    [Fact]
    public void Toggling_a_tag_off_removes_it_from_the_update()
    {
        var tagA = new Tag { Id = 1, Name = "alpha", Slug = "alpha" };
        var post = new Post
        {
            Id = 3,
            Title = "T",
            Slug = "t",
            Content = "C",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        post.PostTags.Add(new PostTag { PostId = 3, TagId = 1, Tag = tagA });
        SetupPost(post);
        SetupTags(tagA);
        _tagRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(tagA);
        _postRepoMock.Setup(r => r.UpdateAsync(It.IsAny<Post>())).Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 3));
        cut.Find(".jb-admin-tag-list input[type=checkbox]").Change(false);
        cut.Find("form").Submit();

        _postRepoMock.Verify(r => r.UpdateAsync(It.Is<Post>(p =>
            p.PostTags.Count == 0)), Times.Once);
    }

    [Fact]
    public void EditPost_links_back_to_posts_list()
    {
        SetupPost(new Post { Id = 1, Title = "T", Content = "C", Slug = "t" });
        SetupTags();

        var cut = Render<EditPost>(p => p.Add(x => x.Id, 1));

        var backLink = cut.FindAll("a")
            .FirstOrDefault(a => a.GetAttribute("href") == "/admin/posts");
        backLink.Should().NotBeNull();
    }

    private void SetupPost(Post post)
    {
        _postRepoMock.Setup(r => r.GetByIdAsync(post.Id)).ReturnsAsync(post);
    }

    private void SetupTags(params Tag[] tags)
    {
        _tagRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(tags.ToList());
    }
}
