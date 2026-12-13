using Bunit;
using FluentAssertions;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Web.Components.Blog;
using JoeBlogs.Web.Components.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages;

public class PublicPageTests : BunitContext
{
    private readonly Mock<IPostService> _posts = new();
    private readonly Mock<ITagService> _tags = new();
    private bool _notFoundRaised;

    public PublicPageTests()
    {
        Services.AddSingleton(_posts.Object);
        Services.AddSingleton(_tags.Object);
        _tags.Setup(t => t.GetAllTagsWithCountsAsync()).ReturnsAsync(new[]
        {
            new TagDto { Id = 1, Name = "Blazor", Slug = "blazor", PostCount = 1 }
        });
        _tags.Setup(t => t.GetTagBySlugAsync("blazor")).ReturnsAsync(new TagDto { Id = 1, Name = "Blazor", Slug = "blazor" });
        Services.GetRequiredService<NavigationManager>().OnNotFound += (_, _) => _notFoundRaised = true;
    }

    private static PostSummaryDto Summary(string slug) => new()
    {
        Id = 1, Title = slug, Slug = slug, DisplayContent = "Body", PostType = PostType.Short,
        IsPublished = true, PublishedAt = new DateTime(2026, 3, 9, 10, 0, 0, DateTimeKind.Utc)
    };

    [Fact]
    public void Home_renders_one_section_per_day_from_the_service()
    {
        _posts.Setup(p => p.GetPublishedPostsByDayAsync(null)).ReturnsAsync(new[]
        {
            new PostDayGroupDto(new DateOnly(2026, 3, 10), new[] { Summary("a"), Summary("b") }),
            new PostDayGroupDto(new DateOnly(2026, 3, 9), new[] { Summary("c") })
        });

        var cut = Render<Home>();

        cut.FindComponent<DayFeed>();
        cut.FindAll("section.jb-day").Select(d => d.QuerySelectorAll("article").Length).Should().Equal(2, 1);
        cut.FindAll(".jb-title").Select(t => t.TextContent).Should().Equal("a", "b", "c");
    }

    [Fact]
    public void Home_shows_no_day_heading_or_post_count()
    {
        _posts.Setup(p => p.GetPublishedPostsByDayAsync(null)).ReturnsAsync(new[]
        {
            new PostDayGroupDto(new DateOnly(2026, 3, 10), new[] { Summary("a"), Summary("b") })
        });

        var cut = Render<Home>();

        cut.FindAll("section.jb-day > h2").Should().BeEmpty();
        cut.FindAll(".jb-day-heading, .jb-day-count").Should().BeEmpty();
        cut.Markup.Should().NotContain("2 posts");
    }

    [Fact]
    public void BlogPost_renders_post_and_neighbour_links()
    {
        _posts.Setup(p => p.GetPublishedPostBySlugAsync("middle")).ReturnsAsync(new PublishedPostDto(
            new PostDto { Title = "Middle", Slug = "middle", Content = "**Hi**", PublishedAt = new DateTime(2026, 3, 9) },
            new PostNavLinkDto("Older one", "older"),
            new PostNavLinkDto("Newer one", "newer")));

        var cut = Render<BlogPost>(p => p.Add(c => c.Slug, "middle"));

        cut.Find("h1.post-title").TextContent.Should().Be("Middle");
        cut.Find(".post-body").InnerHtml.Should().Contain("<strong>Hi</strong>");
        cut.Find("a.post-nav-prev").GetAttribute("href").Should().Be("/blog/older");
        cut.Find("a.post-nav-next").GetAttribute("href").Should().Be("/blog/newer");
        _notFoundRaised.Should().BeFalse();
    }

    [Fact]
    public void BlogPost_signals_not_found_for_missing_or_draft_posts()
    {
        _posts.Setup(p => p.GetPublishedPostBySlugAsync("draft")).ReturnsAsync((PublishedPostDto?)null);

        var cut = Render<BlogPost>(p => p.Add(c => c.Slug, "draft"));

        _notFoundRaised.Should().BeTrue();
        cut.FindAll("article").Should().BeEmpty();
    }

    [Fact]
    public void TagPage_renders_tagged_posts_by_day()
    {
        _posts.Setup(p => p.GetPublishedPostsByDayAsync("blazor")).ReturnsAsync(new[]
        {
            new PostDayGroupDto(new DateOnly(2026, 3, 9), new[] { Summary("a") })
        });

        var cut = Render<TagPage>(p => p.Add(c => c.Slug, "blazor"));

        cut.Find(".tag-active-name").TextContent.Should().Be("Blazor");
        cut.Find(".tag-count").TextContent.Should().Be("1 post");
        cut.FindComponent<DayFeed>().FindAll("section.jb-day article").Should().HaveCount(1);
        cut.FindAll(".jb-day-heading").Should().BeEmpty();
        _notFoundRaised.Should().BeFalse();
        _tags.Verify(t => t.GetAllTagsWithCountsAsync(), Times.Never); // the cloud is only for the empty state
    }

    [Fact]
    public void TagPage_with_no_posts_offers_the_tag_cloud()
    {
        _posts.Setup(p => p.GetPublishedPostsByDayAsync("blazor")).ReturnsAsync(Array.Empty<PostDayGroupDto>());

        var cut = Render<TagPage>(p => p.Add(c => c.Slug, "blazor"));

        cut.Find(".tag-empty").TextContent.Should().Contain("Nothing tagged Blazor yet.");
        cut.FindAll(".tag-empty .jb-tag-link").Should().ContainSingle();
    }

    [Fact]
    public void TagPage_signals_not_found_for_unknown_tag()
    {
        _posts.Setup(p => p.GetPublishedPostsByDayAsync("nope")).ReturnsAsync(Array.Empty<PostDayGroupDto>());

        Render<TagPage>(p => p.Add(c => c.Slug, "nope"));

        _notFoundRaised.Should().BeTrue();
    }

    [Theory]
    [InlineData(typeof(Home))]
    [InlineData(typeof(BlogPost))]
    [InlineData(typeof(TagPage))]
    [InlineData(typeof(JoeBlogs.Web.Components.Pages.Tags))]
    public void Public_pages_are_statically_rendered(Type page)
    {
        // No @rendermode: public pages are server-rendered HTML with no SignalR circuit.
        page.GetCustomAttributes(typeof(RenderModeAttribute), inherit: true).Should().BeEmpty();
    }
}
