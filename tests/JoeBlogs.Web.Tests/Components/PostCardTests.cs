using Bunit;
using FluentAssertions;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Domain.Entities;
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
    public void PostCard_shows_the_date_line_under_the_title_and_before_the_body()
    {
        var post = CreateShortPost();
        post.PublishedAt = new DateTime(2026, 12, 11, 9, 14, 0, DateTimeKind.Utc);

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        var children = cut.Find("article").Children.Select(e => e.ClassName).ToList();
        children.Take(3).Should().Equal("jb-title", "jb-dateline", "jb-body jb-prose jb-prose-card");
        var time = cut.Find(".jb-dateline time");
        time.TextContent.Should().Be("09:14  |  Friday 11th December 2026");
        time.GetAttribute("datetime").Should().Be(post.PublishedAt.Value.ToString("o"));
        cut.Find(".jb-dateline sup").TextContent.Should().Be("th");
        cut.FindAll(".jb-time").Should().BeEmpty();
    }

    [Fact]
    public void PostCard_TruncatedPost_RendersExcerptAndReadMore()
    {
        var post = CreateLongPost();

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.Find(".jb-excerpt").TextContent.Should().Contain("Truncated body text");
        cut.Find(".jb-readmore").GetAttribute("href").Should().Be("/blog/test-post");
    }

    [Fact]
    public void PostCard_TruncatedExcerpt_with_unclosed_html_keeps_read_more_outside_it()
    {
        var post = CreateLongPost();
        post.DisplayContent = "Intro paragraph\n\n<div class=\"note\">an unclosed block cut short …";

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.FindAll(".jb-excerpt > .jb-readmore-row").Should().ContainSingle();
        cut.FindAll(".jb-excerpt div .jb-readmore").Should().BeEmpty();
    }

    [Fact]
    public void PostCard_strips_script_from_rendered_content()
    {
        var post = CreateShortPost();
        post.DisplayContent = "Hello\n\n<script>alert('x')</script>";

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.FindAll("script").Should().BeEmpty();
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
    public void PostCard_ShortPost_RendersBody_AndTitle_ButNoReadMore()
    {
        var post = CreateShortPost();

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.Find(".jb-body").TextContent.Should().Contain("A quick note");
        var titleLink = cut.Find(".jb-title a");
        titleLink.GetAttribute("href").Should().Be("/blog/quick-note");
        titleLink.TextContent.Should().Be("A Quick Note Title");
        cut.FindAll(".jb-readmore").Should().BeEmpty();
    }

    [Fact]
    public void PostCard_TitleIsAlwaysRendered_RegardlessOfTruncation()
    {
        var truncated = CreateLongPost();
        var fullLong = CreateLongPost();
        fullLong.IsTruncated = false;
        var shortPost = CreateShortPost();

        Render<PostCard>(p => p.Add(c => c.Post, truncated)).FindAll(".jb-title").Should().NotBeEmpty();
        Render<PostCard>(p => p.Add(c => c.Post, fullLong)).FindAll(".jb-title").Should().NotBeEmpty();
        Render<PostCard>(p => p.Add(c => c.Post, shortPost)).FindAll(".jb-title").Should().NotBeEmpty();
    }

    [Fact]
    public void PostCard_ShortPost_DoesNotShowReadTime()
    {
        var post = CreateShortPost();

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.FindAll(".jb-readtime").Should().BeEmpty();
    }

    [Fact]
    public void PostCard_LongPost_NotTruncated_RendersFullContent_WithoutReadMore()
    {
        var post = CreateLongPost();
        post.IsTruncated = false;
        post.DisplayContent = "Full body that is quite long but rendered inline.";

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.Find(".jb-body").TextContent.Should().Contain("Full body that is quite long");
        cut.FindAll(".jb-readmore").Should().BeEmpty();
        cut.FindAll(".jb-excerpt").Should().BeEmpty();
    }

    [Fact]
    public void PostCard_RendersDisplayContentAsMarkdown()
    {
        var post = CreateShortPost();
        post.DisplayContent = "**bold** and *italic*";

        var cut = Render<PostCard>(p => p.Add(c => c.Post, post));

        cut.Find(".jb-body").InnerHtml.Should().Contain("<strong>bold</strong>");
        cut.Find(".jb-body").InnerHtml.Should().Contain("<em>italic</em>");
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
        DisplayContent = "Truncated body text of the post …",
        IsTruncated = true,
        IsPublished = true,
        PublishedAt = new DateTime(2025, 6, 15),
        ReadTimeMinutes = 3,
        Tags = new List<TagDto>()
    };

    private static PostSummaryDto CreateShortPost() => new()
    {
        Id = 2,
        PostType = PostType.Short,
        Title = "A Quick Note Title",
        Slug = "quick-note",
        DisplayContent = "A quick note about something.",
        IsTruncated = false,
        IsPublished = true,
        PublishedAt = new DateTime(2025, 6, 15),
        ReadTimeMinutes = 1,
        Tags = new List<TagDto>()
    };
}
