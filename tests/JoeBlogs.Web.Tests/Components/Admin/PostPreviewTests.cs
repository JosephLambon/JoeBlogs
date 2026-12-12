using Bunit;
using FluentAssertions;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Web.Components.Admin;

namespace JoeBlogs.Web.Tests.Components.Admin;

public class PostPreviewTests : BunitContext
{
    private static readonly TagDto[] AllTags =
    [
        new() { Id = 1, Name = "Blazor", Slug = "blazor" },
        new() { Id = 2, Name = "C#", Slug = "csharp" }
    ];

    private IRenderedComponent<PostPreview> RenderPreview(PostInputDto post) =>
        Render<PostPreview>(p => p.Add(c => c.Post, post).Add(c => c.Tags, AllTags));

    [Fact]
    public void An_empty_form_shows_placeholders()
    {
        var cut = RenderPreview(new CreatePostDto());

        cut.Find(".jb-admin-published-title").TextContent.Should().Be("Untitled post");
        cut.Find(".jb-admin-published-meta").TextContent.Should().StartWith("Draft");
        cut.Find(".jb-admin-preview-empty").TextContent.Should().Be("Nothing to preview yet.");
        cut.FindAll(".jb-admin-published-tags").Should().BeEmpty();
    }

    [Fact]
    public void Renders_sanitised_markdown_with_prefixed_ids()
    {
        var cut = RenderPreview(new CreatePostDto { Title = "T", Content = "## Intro\n\n<script>alert(1)</script>\n\n**bold**" });

        var body = cut.Find(".jb-admin-published-body");
        body.QuerySelector("h2")!.Id.Should().Be("preview-intro");
        body.InnerHtml.Should().Contain("<strong>bold</strong>").And.NotContain("<script");
    }

    [Fact]
    public void Names_only_the_selected_tags()
    {
        var cut = RenderPreview(new UpdatePostDto { Title = "T", Content = "C", IsPublished = true, TagIds = [2] });

        cut.Find(".jb-admin-published-meta").TextContent.Should().StartWith("Published");
        cut.FindAll(".jb-admin-published-tag").Select(t => t.TextContent).Should().Equal("C#");
    }
}
