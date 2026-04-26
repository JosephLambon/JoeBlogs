using Bunit;
using FluentAssertions;
using JoeBlogs.Core.DTOs;
using JoeBlogs.Core.Models;
using JoeBlogs.Web.Components.Blog;

namespace JoeBlogs.Web.Tests.Components;

public class PostCardTests : BunitContext
{
    [Fact]
    public void PostCard_LongPost_RendersTitleAsLink()
    {
        var post = CreateLongPost();

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        var titleLink = cut.Find(".jb-title a");
        titleLink.GetAttribute("href").Should().Be("/blog/test-post");
        titleLink.TextContent.Should().Be("Test Post Title");
    }

    [Fact]
    public void PostCard_LongPost_RendersExcerptAndReadMore()
    {
        var post = CreateLongPost();

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.Find(".jb-excerpt").TextContent.Should().Contain("This is a summary");
        cut.Find(".jb-readmore").GetAttribute("href").Should().Be("/blog/test-post");
    }

    [Fact]
    public void PostCard_LongPost_RendersReadTime()
    {
        var post = CreateLongPost();
        post.ReadTimeMinutes = 5;

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.Find(".jb-readtime").TextContent.Should().Contain("5 min read");
    }

    [Fact]
    public void PostCard_ShortPost_RendersBodyOnly()
    {
        var post = CreateShortPost();

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.Find(".jb-body").TextContent.Should().Contain("A quick note");
        cut.FindAll(".jb-title").Should().BeEmpty();
        cut.FindAll(".jb-readmore").Should().BeEmpty();
    }

    [Fact]
    public void PostCard_ShortPost_DoesNotShowReadTime()
    {
        var post = CreateShortPost();

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.FindAll(".jb-readtime").Should().BeEmpty();
    }

    [Fact]
    public void PostCard_RendersTags()
    {
        var post = CreateLongPost();
        post.Tags = new List<TagDto>
        {
            new() { Name = "C#", Slug = "csharp" },
            new() { Name = "Blazor", Slug = "blazor" }
        };

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.FindAll(".jb-tag").Should().HaveCount(2);
    }

    [Fact]
    public void PostCard_HasPostTypeClass()
    {
        var longPost = CreateLongPost();
        var shortPost = CreateShortPost();

        var longCut = Render<PostCard>(p => p.Add(c => c.Post, longPost));
        var shortCut = Render<PostCard>(p => p.Add(c => c.Post, shortPost));

        longCut.Find("article").ClassList.Should().Contain("jb-post-long");
        shortCut.Find("article").ClassList.Should().Contain("jb-post-short");
    }

    private static PostSummaryDto CreateLongPost() => new()
    {
        Id = 1,
        PostType = PostType.Long,
        Title = "Test Post Title",
        Slug = "test-post",
        Summary = "This is a summary of the post.",
        IsPublished = true,
        PublishedAt = new DateTime(2025, 6, 15),
        ReadTimeMinutes = 3,
        Tags = new List<TagDto>()
    };

    private static PostSummaryDto CreateShortPost() => new()
    {
        Id = 2,
        PostType = PostType.Short,
        Title = "",
        Slug = "quick-note",
        Summary = "A quick note about something.",
        IsPublished = true,
        PublishedAt = new DateTime(2025, 6, 15),
        ReadTimeMinutes = 0,
        Tags = new List<TagDto>()
    };
}
