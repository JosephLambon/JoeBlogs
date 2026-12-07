using Bunit;
using FluentAssertions;
using JoeBlogs.Application;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Web.Components.Pages.Admin;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

public class NewPostTests : AdminPageTestContext
{
    public NewPostTests()
    {
        PostService.Setup(s => s.CreatePostAsync(It.IsAny<CreatePostDto>()))
            .ReturnsAsync(ServiceResult<PostDto>.Success(new PostDto { Id = 1 }));
    }

    [Fact]
    public void NewPost_renders_heading_and_form_fields()
    {
        SetupTags();

        var cut = Render<NewPost>();

        cut.Find("h1").TextContent.Should().Be("New post");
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
    public void NewPost_renders_display_in_full_checkbox_with_threshold_hint()
    {
        SetupTags();

        var cut = Render<NewPost>();

        cut.FindAll(".jb-admin-toggle input[type=checkbox]").Should().HaveCountGreaterThanOrEqualTo(2);
        cut.Markup.Should().Contain("Display in full on the home page");
        cut.Markup.Should().Contain("longer than 2000 characters");
    }

    [Fact]
    public void NewPost_renders_write_preview_toggle_with_write_active_by_default()
    {
        SetupTags();

        var cut = Render<NewPost>();

        cut.Find("button.jb-admin-mode-write").ClassList.Should().Contain("jb-admin-mode-active");
        cut.Find("button.jb-admin-mode-preview").ClassList.Should().NotContain("jb-admin-mode-active");
        cut.FindAll(".jb-admin-preview").Should().BeEmpty();
        // Flag off: the side-by-side editor is not offered.
        cut.FindAll("button.jb-admin-mode-split").Should().BeEmpty();
        cut.FindAll(".jb-admin-form-wide").Should().BeEmpty();
    }

    [Fact]
    public void Clicking_preview_renders_sanitised_markdown()
    {
        SetupTags();

        var cut = Render<NewPost>();
        cut.Find("#post-content").Change("**bold** and *italic*\n\n<script>alert(1)</script>");
        cut.Find("button.jb-admin-mode-preview").Click();

        cut.FindAll("#post-content").Should().BeEmpty();
        var preview = cut.Find(".jb-admin-preview");
        preview.InnerHtml.Should().Contain("<strong>bold</strong>");
        preview.InnerHtml.Should().Contain("<em>italic</em>");
        preview.InnerHtml.Should().NotContain("<script");
    }

    [Fact]
    public void Clicking_write_returns_to_textarea_with_content_preserved()
    {
        SetupTags();

        var cut = Render<NewPost>();
        cut.Find("#post-content").Change("Hello world");
        cut.Find("button.jb-admin-mode-preview").Click();
        cut.Find("button.jb-admin-mode-write").Click();

        cut.Find("#post-content").GetAttribute("value").Should().Be("Hello world");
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
    public void Preview_and_write_buttons_do_not_submit_the_form()
    {
        SetupTags();

        var cut = Render<NewPost>();
        cut.Find("#post-content").Change("Some body");
        cut.Find("button.jb-admin-mode-preview").Click();

        PostService.Verify(s => s.CreatePostAsync(It.IsAny<CreatePostDto>()), Times.Never);
    }

    [Fact]
    public void NewPost_renders_a_checkbox_per_tag_or_empty_state()
    {
        SetupTags(new TagDto { Id = 1, Name = "alpha" }, new TagDto { Id = 2, Name = "beta" });

        var cut = Render<NewPost>();

        cut.FindAll(".jb-admin-tag-list input[type=checkbox]").Should().HaveCount(2);
    }

    [Fact]
    public void NewPost_renders_empty_tags_state()
    {
        SetupTags();

        Render<NewPost>().Markup.Should().Contain("No tags available");
    }

    [Fact]
    public void NewPost_links_back_to_posts_list()
    {
        SetupTags();

        var cut = Render<NewPost>();

        cut.FindAll("a").Should().Contain(a => a.GetAttribute("href") == "/admin/posts");
    }

    [Fact]
    public void Submitting_empty_form_shows_validation_and_does_not_call_service()
    {
        SetupTags();

        var cut = Render<NewPost>();
        cut.Find("form").Submit();

        cut.FindAll(".jb-admin-validation").Should().NotBeEmpty();
        cut.Markup.Should().Contain("Title is required.");
        PostService.Verify(s => s.CreatePostAsync(It.IsAny<CreatePostDto>()), Times.Never);
    }

    [Fact]
    public void Title_without_letters_or_numbers_is_rejected_inline()
    {
        SetupTags();

        var cut = Render<NewPost>();
        cut.Find("#post-title").Change("!!!");

        cut.Markup.Should().Contain("Title must contain at least one letter or number.");
    }

    [Fact]
    public void Submitting_valid_form_binds_the_dto_directly_and_navigates()
    {
        SetupTags(new TagDto { Id = 7, Name = "blazor" });

        var cut = Render<NewPost>();
        cut.Find("#post-title").Change("Hello");
        cut.Find("#post-content").Change("Body");
        var toggles = cut.FindAll(".jb-admin-toggle input[type=checkbox]");
        toggles[0].Change(true); // DisplayInFull
        cut.FindAll(".jb-admin-toggle input[type=checkbox]")[1].Change(true); // Publish
        cut.Find(".jb-admin-tag-list input[type=checkbox]").Change(true);
        cut.Find("form").Submit();

        PostService.Verify(s => s.CreatePostAsync(It.Is<CreatePostDto>(d =>
            d.Title == "Hello" && d.Content == "Body" && d.DisplayInFull && d.IsPublished
            && d.TagIds.SequenceEqual(new[] { 7 }))), Times.Once);
        CurrentUri.Should().EndWith("/admin/posts");
    }

    [Fact]
    public void Service_validation_errors_are_shown_inline_and_page_stays()
    {
        SetupTags();
        PostService.Setup(s => s.CreatePostAsync(It.IsAny<CreatePostDto>()))
            .ReturnsAsync(Invalid<PostDto>("TagIds", "One or more selected tags no longer exist."));

        var cut = Render<NewPost>();
        cut.Find("#post-title").Change("Hello");
        cut.Find("#post-content").Change("Body");
        cut.Find("form").Submit();

        cut.Find(".jb-admin-tags .jb-admin-validation").TextContent
            .Should().Contain("One or more selected tags no longer exist.");
        CurrentUri.Should().NotEndWith("/admin/posts");
        cut.Find("button.jb-admin-submit").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Changing_the_tag_selection_clears_a_tag_error_from_the_server()
    {
        SetupTags(new TagDto { Id = 7, Name = "blazor" });
        PostService.Setup(s => s.CreatePostAsync(It.IsAny<CreatePostDto>()))
            .ReturnsAsync(Invalid<PostDto>("TagIds", "One or more selected tags no longer exist."));

        var cut = Render<NewPost>();
        cut.Find("#post-title").Change("Hello");
        cut.Find("#post-content").Change("Body");
        cut.Find(".jb-admin-tag-list input[type=checkbox]").Change(true);
        cut.Find("form").Submit();
        cut.Markup.Should().Contain("no longer exist");

        cut.Find(".jb-admin-tag-list input[type=checkbox]").Change(false);

        cut.Markup.Should().NotContain("no longer exist");
    }

    [Fact]
    public void Unexpected_failure_shows_generic_message_without_exception_details()
    {
        SetupTags();
        PostService.Setup(s => s.CreatePostAsync(It.IsAny<CreatePostDto>()))
            .ThrowsAsync(new InvalidOperationException("23505: duplicate key value violates unique constraint \"IX_Posts_Slug\""));

        var cut = Render<NewPost>();
        cut.Find("#post-title").Change("Hello");
        cut.Find("#post-content").Change("Body");
        cut.Find("form").Submit();

        var error = cut.Find(".jb-admin-error").TextContent;
        error.Should().Be("Could not save the post. Please try again.");
        cut.Markup.Should().NotContain("IX_Posts_Slug");
    }

    private void SetupTags(params TagDto[] tags) =>
        TagService.Setup(s => s.GetAllTagsAsync()).ReturnsAsync(tags);
}
