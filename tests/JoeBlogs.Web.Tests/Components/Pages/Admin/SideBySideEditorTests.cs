using Bunit;
using FluentAssertions;
using JoeBlogs.Application;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Web.Components.Pages.Admin;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

/// <summary>
/// The post editor with <c>Features:SideBySidePreview</c> on: Write / Split / Preview
/// modes (Split by default), a live "as published" preview and the post's URL.
/// </summary>
public class SideBySideEditorTests : AdminPageTestContext
{
    public SideBySideEditorTests()
    {
        SideBySidePreview = true;
        TagService.Setup(s => s.GetAllTagsAsync()).ReturnsAsync(new[]
        {
            new TagDto { Id = 1, Name = "Blazor" },
            new TagDto { Id = 2, Name = "Writing" }
        });
        PostService.Setup(s => s.CreatePostAsync(It.IsAny<CreatePostDto>()))
            .ReturnsAsync(ServiceResult<PostDto>.Success(new PostDto { Id = 1 }));
        PostService.Setup(s => s.GetSlugPreviewAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);
    }

    [Fact]
    public void Split_is_the_default_showing_the_markdown_and_its_preview_together()
    {
        var cut = Render<NewPost>();

        cut.Find("button.jb-admin-mode-split").GetAttribute("aria-pressed").Should().Be("true");
        cut.Find("button.jb-admin-mode-write").GetAttribute("aria-pressed").Should().Be("false");
        cut.Find("button.jb-admin-mode-preview").GetAttribute("aria-pressed").Should().Be("false");
        cut.FindAll("#post-content").Should().ContainSingle();
        cut.FindAll(".jb-admin-preview").Should().ContainSingle();
        cut.Find("form").ClassList.Should().Contain("jb-admin-form-wide");
    }

    [Fact]
    public void Preview_updates_on_every_keystroke_and_stays_sanitised()
    {
        var cut = Render<NewPost>();

        cut.Find("#post-content").Input("**bold** text\n\n<script>alert(1)</script>");

        var preview = cut.Find(".jb-admin-preview").InnerHtml;
        preview.Should().Contain("<strong>bold</strong>");
        preview.Should().NotContain("<script");
    }

    [Fact]
    public void Typed_content_is_validated_live_and_submitted()
    {
        var cut = Render<NewPost>();

        cut.Find("#post-content").Input("Body");
        cut.Find("#post-content").Input("");
        cut.Find(".jb-admin-content-field .jb-admin-validation").TextContent.Should().Be("Content is required.");
        cut.Find("#post-content").ClassList.Should().Contain("invalid");
        cut.Find("#post-content").GetAttribute("aria-invalid").Should().Be("true");

        cut.Find("#post-title").Change("Hello");
        cut.Find("#post-content").Input("Final body");
        cut.Find("form").Submit();

        PostService.Verify(s => s.CreatePostAsync(It.Is<CreatePostDto>(d =>
            d.Title == "Hello" && d.Content == "Final body")), Times.Once);
    }

    [Fact]
    public void Write_shows_only_the_markdown_and_preview_shows_only_the_preview_keeping_the_content()
    {
        var cut = Render<NewPost>();
        cut.Find("#post-content").Input("## Heading");

        cut.Find("button.jb-admin-mode-write").Click();
        cut.FindAll(".jb-admin-preview").Should().BeEmpty();
        cut.Find("button.jb-admin-mode-write").GetAttribute("aria-pressed").Should().Be("true");

        cut.Find("button.jb-admin-mode-preview").Click();
        cut.FindAll("#post-content").Should().BeEmpty();
        cut.Find(".jb-admin-preview h2").TextContent.Should().Be("Heading");

        cut.Find("button.jb-admin-mode-split").Click();
        cut.Find("#post-content").GetAttribute("value").Should().Be("## Heading");
        PostService.Verify(s => s.CreatePostAsync(It.IsAny<CreatePostDto>()), Times.Never);
    }

    [Fact]
    public void Preview_shows_the_post_as_published_title_read_time_and_chosen_tags()
    {
        var cut = Render<NewPost>();

        var preview = cut.Find(".jb-admin-preview");
        preview.QuerySelector(".jb-admin-published-title")!.TextContent.Should().Be("Untitled post");
        preview.TextContent.Should().Contain("Nothing to preview yet.");

        cut.Find("#post-title").Change("Live preview");
        cut.Find("#post-content").Input(string.Join(' ', Enumerable.Repeat("word", 450)));
        cut.FindAll(".jb-admin-tag-list input[type=checkbox]")[1].Change(true);

        preview = cut.Find(".jb-admin-preview");
        preview.QuerySelector(".jb-admin-published-title")!.TextContent.Should().Be("Live preview");
        preview.QuerySelector(".jb-admin-published-meta")!.TextContent.Should().Be("Draft · 2 min read");
        preview.QuerySelectorAll(".jb-admin-published-tags .jb-admin-published-tag")
            .Select(t => t.TextContent).Should().Equal("Writing");
    }

    [Theory]
    [InlineData("My post", "my-post-2", "/blog/my-post-2")]
    [InlineData("!!!", "", "/blog/…")]
    public void A_new_post_shows_the_url_saving_would_give_it(string title, string slug, string expected)
    {
        PostService.Setup(s => s.GetSlugPreviewAsync(title, null)).ReturnsAsync(slug);
        var cut = Render<NewPost>();

        cut.Find("#post-title").Change(title);

        cut.Find(".jb-admin-slug").TextContent.Should().Be(expected);
    }

    [Fact]
    public void A_draft_shows_the_url_its_title_gives_it_without_clashing_with_itself()
    {
        PostService.Setup(s => s.GetPostForEditAsync(5)).ReturnsAsync(new UpdatePostDto
        {
            Id = 5, Title = "Still drafting", Content = "Body"
        });
        PostService.Setup(s => s.GetSlugPreviewAsync("Still drafting", 5)).ReturnsAsync("still-drafting-2");

        var cut = Render<EditPost>(p => p.Add(c => c.Id, 5));

        cut.Find(".jb-admin-slug").TextContent.Should().Be("/blog/still-drafting-2");
    }

    [Fact]
    public void Preview_heading_ids_never_clash_with_the_form_fields()
    {
        var cut = Render<NewPost>();

        cut.Find("#post-content").Input("## Post content\n\nSee[^1].\n\n[^1]: A note.");

        cut.FindAll("#post-content").Should().ContainSingle().Which.TagName.Should().Be("TEXTAREA");
        var preview = cut.Find(".jb-admin-preview");
        preview.QuerySelector("h2")!.Id.Should().Be("preview-post-content");
        preview.QuerySelectorAll("a[href^='#']").Should().NotBeEmpty()
            .And.OnlyContain(a => a.GetAttribute("href")!.StartsWith("#preview-"));
    }

    [Fact]
    public void A_post_published_before_keeps_its_url_whatever_the_title()
    {
        PostService.Setup(s => s.GetPostForEditAsync(5)).ReturnsAsync(new UpdatePostDto
        {
            Id = 5, Title = "Original", Content = "Body", IsPublished = true, FrozenSlug = "original"
        });

        var cut = Render<EditPost>(p => p.Add(c => c.Id, 5));
        cut.Find("#post-title").Change("A brand new title");

        cut.Find(".jb-admin-slug").TextContent.Should().Be("/blog/original");
        PostService.Verify(s => s.GetSlugPreviewAsync(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
        cut.Find(".jb-admin-published-meta").TextContent.Should().StartWith("Published");
    }

    [Fact]
    public void Sync_scroll_is_on_by_default_offered_only_in_split_and_can_be_turned_off()
    {
        var cut = Render<NewPost>();

        cut.Find(".jb-admin-content-field").GetAttribute("data-sync").Should().Be("on");
        cut.Find(".jb-admin-sync input[type=checkbox]").Change(false);
        cut.Find(".jb-admin-content-field").GetAttribute("data-sync").Should().Be("off");

        cut.Find("button.jb-admin-mode-write").Click();
        cut.FindAll(".jb-admin-sync").Should().BeEmpty();
    }

    [Fact]
    public void A_content_error_from_the_service_is_shown_under_the_panes()
    {
        PostService.Setup(s => s.CreatePostAsync(It.IsAny<CreatePostDto>()))
            .ReturnsAsync(Invalid<PostDto>("Content", "Content is too long."));

        var cut = Render<NewPost>();
        cut.Find("#post-title").Change("Hello");
        cut.Find("#post-content").Input("Body");
        cut.Find("form").Submit();

        cut.Find(".jb-admin-content-field .jb-admin-validation").TextContent.Should().Be("Content is too long.");
    }

    [Fact]
    public void Scroll_sync_is_attached_to_the_content_field()
    {
        var module = JSInterop.SetupModule("./Components/Admin/PostEditor.razor.js");

        Render<NewPost>();

        module.VerifyInvoke("attachScrollSync").Arguments.Single().Should().BeOfType<ElementReference>();
    }

    [Fact]
    public void A_scroll_sync_module_that_fails_to_load_leaves_the_editor_working()
    {
        // bUnit's JS interop cannot fail a module import, so stand in a runtime that does.
        var js = new Mock<IJSRuntime>();
        js.Setup(r => r.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]?>()))
            .ThrowsAsync(new JSException("Failed to fetch dynamically imported module"));
        Services.AddSingleton(js.Object);

        var cut = Render<NewPost>();
        cut.Find("#post-content").Input("**still** works");

        cut.Find(".jb-admin-preview").InnerHtml.Should().Contain("<strong>still</strong>");
    }
}
