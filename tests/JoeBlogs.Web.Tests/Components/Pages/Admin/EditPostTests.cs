using Bunit;
using FluentAssertions;
using JoeBlogs.Application;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Web.Components.Pages.Admin;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

public class EditPostTests : AdminPageTestContext
{
    public EditPostTests()
    {
        TagService.Setup(s => s.GetAllTagsAsync()).ReturnsAsync(new[]
        {
            new TagDto { Id = 1, Name = "alpha" },
            new TagDto { Id = 2, Name = "beta" }
        });
        PostService.Setup(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()))
            .ReturnsAsync(ServiceResult<PostDto>.Success(new PostDto { Id = 5 }));
    }

    private void SetupPost(Action<UpdatePostDto>? configure = null)
    {
        var dto = new UpdatePostDto { Id = 5, Title = "Existing", Content = "Existing body", TagIds = new() { 2 } };
        configure?.Invoke(dto);
        PostService.Setup(s => s.GetPostForEditAsync(5)).ReturnsAsync(dto);
    }

    private IRenderedComponent<EditPost> RenderEdit() => Render<EditPost>(p => p.Add(c => c.Id, 5));

    [Fact]
    public void EditPost_renders_heading_and_update_label()
    {
        SetupPost();

        var cut = RenderEdit();

        cut.Find("h1").TextContent.Should().Be("Edit post");
        cut.Find("button.jb-admin-submit").TextContent.Trim().Should().Be("Update post");
    }

    [Fact]
    public void EditPost_pre_populates_fields_from_the_service()
    {
        SetupPost(d => { d.IsPublished = true; d.DisplayInFull = true; });

        var cut = RenderEdit();

        cut.Find("#post-title").GetAttribute("value").Should().Be("Existing");
        cut.Find("#post-content").GetAttribute("value").Should().Be("Existing body");
        var toggles = cut.FindAll(".jb-admin-toggle input[type=checkbox]");
        toggles[0].HasAttribute("checked").Should().BeTrue();
        toggles[1].HasAttribute("checked").Should().BeTrue();
    }

    [Fact]
    public void EditPost_pre_checks_tags_already_associated_with_the_post()
    {
        SetupPost();

        var boxes = RenderEdit().FindAll(".jb-admin-tag-list input[type=checkbox]");

        boxes[0].HasAttribute("checked").Should().BeFalse();
        boxes[1].HasAttribute("checked").Should().BeTrue();
    }

    [Fact]
    public void EditPost_shows_not_found_when_post_does_not_exist()
    {
        PostService.Setup(s => s.GetPostForEditAsync(5)).ReturnsAsync((UpdatePostDto?)null);

        RenderEdit().Find("[role=alert]").TextContent.Should().Contain("Post not found");
    }

    [Fact]
    public void Submitting_edited_form_calls_update_and_navigates()
    {
        SetupPost();

        var cut = RenderEdit();
        cut.Find("#post-title").Change("Edited");
        cut.Find(".jb-admin-tag-list input[type=checkbox]").Change(true);
        cut.FindAll(".jb-admin-tag-list input[type=checkbox]")[1].Change(false);
        cut.Find("form").Submit();

        PostService.Verify(s => s.UpdatePostAsync(It.Is<UpdatePostDto>(d =>
            d.Id == 5 && d.Title == "Edited" && d.TagIds.SequenceEqual(new[] { 1 }))), Times.Once);
        CurrentUri.Should().EndWith("/admin/posts");
    }

    [Fact]
    public void Submitting_invalid_form_shows_validation_and_does_not_call_update()
    {
        SetupPost();

        var cut = RenderEdit();
        cut.Find("#post-title").Change("");
        cut.Find("form").Submit();

        cut.FindAll(".jb-admin-validation").Should().NotBeEmpty();
        PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Never);
    }

    [Fact]
    public void Update_reporting_not_found_shows_not_found_instead_of_success()
    {
        SetupPost();
        PostService.Setup(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()))
            .ReturnsAsync(ServiceResult<PostDto>.NotFound());

        var cut = RenderEdit();
        cut.Find("form").Submit();

        cut.Find("[role=alert]").TextContent.Should().Contain("Post not found");
        CurrentUri.Should().NotEndWith("/admin/posts");
    }

    [Fact]
    public void Service_validation_errors_are_shown_inline()
    {
        SetupPost();
        PostService.Setup(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()))
            .ReturnsAsync(Invalid<PostDto>("Title", "Server says no."));

        var cut = RenderEdit();
        cut.Find("form").Submit();

        cut.Markup.Should().Contain("Server says no.");
    }

    [Fact]
    public void Unexpected_failure_shows_generic_message()
    {
        SetupPost();
        PostService.Setup(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()))
            .ThrowsAsync(new Exception("Npgsql: connection refused at 10.0.0.1"));

        var cut = RenderEdit();
        cut.Find("form").Submit();

        // Inside the sticky save bar, so the message is on screen wherever the admin clicked save.
        cut.Find(".jb-admin-actions-row .jb-admin-error").TextContent.Should().Be("Could not update the post. Please try again.");
        cut.Markup.Should().NotContain("Npgsql");
    }

    [Fact]
    public void Action_bar_holds_cancel_then_update_and_reports_no_changes_until_an_edit()
    {
        SetupPost();

        var cut = RenderEdit();

        var bar = cut.Find(".jb-admin-actions-row");
        bar.QuerySelector("a.jb-admin-cancel")!.GetAttribute("href").Should().Be("/admin/posts");
        bar.QuerySelector("button.jb-admin-submit")!.TextContent.Trim().Should().Be("Update post");
        cut.FindAll(".jb-admin-unsaved").Should().BeEmpty();
    }

    [Fact]
    public void Action_bar_reports_unsaved_changes_after_a_title_edit()
    {
        SetupPost();

        var cut = RenderEdit();
        cut.Find("#post-title").Change("Edited");

        cut.Find(".jb-admin-actions-row .jb-admin-unsaved").TextContent.Should().Be("Unsaved changes");
    }

    [Fact]
    public void Action_bar_reports_unsaved_changes_after_a_toggle_is_ticked()
    {
        SetupPost();

        var cut = RenderEdit();
        cut.Find(".jb-admin-toggle input[type=checkbox]").Change(true);

        cut.FindAll(".jb-admin-unsaved").Should().ContainSingle();
    }

    [Fact]
    public void Action_bar_clears_unsaved_changes_when_edits_are_reverted()
    {
        SetupPost();

        var cut = RenderEdit();
        cut.Find("#post-title").Change("Edited");
        cut.FindAll(".jb-admin-unsaved").Should().ContainSingle();
        cut.Find("#post-title").Change("Existing");
        cut.Find(".jb-admin-tag-list input[type=checkbox]").Change(true);
        cut.Find(".jb-admin-tag-list input[type=checkbox]").Change(false);

        cut.FindAll(".jb-admin-unsaved").Should().BeEmpty();
    }

    [Fact]
    public void EditPost_links_back_to_posts_list()
    {
        SetupPost();

        RenderEdit().FindAll("a").Should().Contain(a => a.GetAttribute("href") == "/admin/posts");
    }
}
