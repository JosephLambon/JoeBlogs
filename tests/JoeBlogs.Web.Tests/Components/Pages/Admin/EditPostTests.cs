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
        PostService.Setup(s => s.GetPostForEditAsync(5)).ReturnsAsync(new PostForEditDto(dto, null));
    }

    private IRenderedComponent<EditPost> RenderEdit() => Render<EditPost>(p => p.Add(c => c.Id, 5));

    // Advances the auto-save clock, then waits for the renderer to run what the tick queued on it.
    private async Task TickAsync(IRenderedComponent<EditPost> cut, int seconds = 5)
    {
        Clock.Advance(TimeSpan.FromSeconds(seconds));
        await cut.InvokeAsync(() => { });
    }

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
        PostService.Setup(s => s.GetPostForEditAsync(5)).ReturnsAsync((PostForEditDto?)null);

        RenderEdit().Find("[role=alert]").TextContent.Should().Contain("Post not found");
    }

    [Fact]
    public void Submitting_edited_form_calls_update_and_stays_on_the_page()
    {
        SetupPost();

        var cut = RenderEdit();
        var startUri = CurrentUri;
        cut.Find("#post-title").Change("Edited");
        cut.Find(".jb-admin-tag-list input[type=checkbox]").Change(true);
        cut.FindAll(".jb-admin-tag-list input[type=checkbox]")[1].Change(false);
        cut.Find("form").Submit();

        PostService.Verify(s => s.UpdatePostAsync(It.Is<UpdatePostDto>(d =>
            d.Id == 5 && d.Title == "Edited" && d.TagIds.SequenceEqual(new[] { 1 }))), Times.Once);
        CurrentUri.Should().Be(startUri);
        cut.Find("#post-title").GetAttribute("value").Should().Be("Edited");
        cut.FindAll(".jb-admin-unsaved").Should().BeEmpty();
        cut.Find(".jb-admin-actions-row .jb-admin-saved").TextContent.Should().Be("All changes saved");
    }

    [Fact]
    public void Every_save_in_a_row_counts_as_saved()
    {
        SetupPost();

        var cut = RenderEdit();
        cut.Find("#post-title").Change("First");
        cut.Find("form").Submit();
        cut.Find("#post-title").Change("Second");
        cut.Find("form").Submit();

        cut.FindAll(".jb-admin-unsaved").Should().BeEmpty();
        PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Exactly(2));
    }

    [Fact]
    public void Edits_typed_while_a_save_is_in_flight_stay_unsaved()
    {
        SetupPost();
        var save = new TaskCompletionSource<ServiceResult<PostDto>>();
        PostService.Setup(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>())).Returns(save.Task);

        var cut = RenderEdit();
        cut.Find("#post-title").Change("First");
        cut.Find("form").Submit();
        cut.Find("#post-title").Change("Second");
        cut.InvokeAsync(() => save.SetResult(ServiceResult<PostDto>.Success(new PostDto { Id = 5 })));

        cut.WaitForAssertion(() => cut.Find("button.jb-admin-submit").TextContent.Trim().Should().Be("Update post"));
        cut.FindAll(".jb-admin-unsaved").Should().ContainSingle();
        // The service saw the form as it was when save was pressed, not the live, still-changing model.
        PostService.Verify(s => s.UpdatePostAsync(It.Is<UpdatePostDto>(d => d.Title == "First")), Times.Once);
    }

    [Fact]
    public void First_publish_shows_the_now_frozen_slug()
    {
        SetupPost();
        PostService.Setup(s => s.GetSlugPreviewAsync(It.IsAny<string>(), 5)).ReturnsAsync("existing");
        PostService.Setup(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()))
            .ReturnsAsync(ServiceResult<PostDto>.Success(new PostDto { Id = 5, Slug = "existing", IsSlugFrozen = true }));

        var cut = RenderEdit();
        cut.FindAll(".jb-admin-toggle input[type=checkbox]")[1].Change(true);
        cut.Find("form").Submit();
        cut.Find("#post-title").Change("Retitled");

        cut.Find(".jb-admin-slug").TextContent.Should().Be("/blog/existing");
        PostService.Verify(s => s.GetSlugPreviewAsync("Retitled", 5), Times.Never);
        cut.Find(".jb-admin-unsaved").TextContent.Should().Be("Unsaved changes"); // only the retitle

        cut.Find("#post-title").Change("Existing");
        cut.FindAll(".jb-admin-unsaved").Should().BeEmpty(); // the frozen slug is not a form change
        cut.Find(".jb-admin-saved").TextContent.Should().Be("All changes saved");
    }

    [Fact]
    public async Task Auto_save_saves_unsaved_changes_every_five_seconds()
    {
        SetupPost();

        var cut = RenderEdit();
        cut.Find("#post-title").Change("Edited");
        await TickAsync(cut, 4);
        PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Never);
        await TickAsync(cut, 1);

        cut.WaitForAssertion(() => cut.Find(".jb-admin-saved").TextContent.Should().Be("All changes saved"));
        PostService.Verify(s => s.UpdatePostAsync(It.Is<UpdatePostDto>(d => d.Title == "Edited")), Times.Once);

        await TickAsync(cut);
        PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Once);
    }

    [Fact]
    public async Task Auto_save_does_nothing_without_changes()
    {
        SetupPost();

        var cut = RenderEdit();
        await TickAsync(cut, 15);

        PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Never);
    }

    [Fact]
    public async Task Auto_save_leaves_published_posts_alone_so_half_typed_edits_never_go_live()
    {
        SetupPost(d => d.IsPublished = true);

        var cut = RenderEdit();
        cut.Find("#post-title").Change("Half-typed");
        await TickAsync(cut);
        cut.FindAll(".jb-admin-toggle input[type=checkbox]")[1].Change(false); // nor unpublishes it
        await TickAsync(cut);

        PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Never);
        cut.FindAll(".jb-admin-unsaved").Should().ContainSingle();
    }

    [Fact]
    public async Task Save_clicked_during_an_auto_save_runs_once_it_finishes()
    {
        SetupPost();
        var autoSave = new TaskCompletionSource<ServiceResult<PostDto>>();
        PostService.SetupSequence(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()))
            .Returns(autoSave.Task)
            .ReturnsAsync(ServiceResult<PostDto>.Success(new PostDto { Id = 5 }));

        var cut = RenderEdit();
        cut.Find("#post-title").Change("Edited");
        await TickAsync(cut);
        cut.FindAll(".jb-admin-toggle input[type=checkbox]")[1].Change(true);
        cut.Find("form").Submit();
        await cut.InvokeAsync(() => autoSave.SetResult(ServiceResult<PostDto>.Success(new PostDto { Id = 5 })));

        cut.WaitForAssertion(() => PostService.Verify(s => s.UpdatePostAsync(
            It.Is<UpdatePostDto>(d => d.Title == "Edited" && d.IsPublished)), Times.Once));
        cut.FindAll(".jb-admin-unsaved").Should().BeEmpty();
    }

    [Fact]
    public async Task Auto_save_never_publishes_a_draft()
    {
        SetupPost();

        var cut = RenderEdit();
        cut.FindAll(".jb-admin-toggle input[type=checkbox]")[1].Change(true);
        await TickAsync(cut);

        PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Never);
        cut.FindAll(".jb-admin-unsaved").Should().ContainSingle();
    }

    [Fact]
    public async Task Auto_save_skips_an_invalid_form()
    {
        SetupPost();

        var cut = RenderEdit();
        cut.Find("#post-title").Change("");
        await TickAsync(cut);

        PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Never);
    }

    [Fact]
    public async Task Auto_save_does_not_retry_values_that_already_failed()
    {
        SetupPost();
        PostService.Setup(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()))
            .ThrowsAsync(new Exception("database down"));

        var cut = RenderEdit();
        cut.Find("#post-title").Change("Edited");
        await TickAsync(cut);
        cut.WaitForAssertion(() => cut.Find(".jb-admin-error").Should().NotBeNull());
        await TickAsync(cut, 10);

        PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Once);

        cut.Find("#post-title").Change("Edited again");
        await TickAsync(cut);
        cut.WaitForAssertion(() =>
            PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Exactly(2)));
    }

    [Fact]
    public async Task Auto_save_stops_when_the_page_is_disposed()
    {
        SetupPost();

        var cut = RenderEdit();
        cut.Find("#post-title").Change("Edited");
        await DisposeComponentsAsync();
        Clock.Advance(TimeSpan.FromSeconds(5));
        await Renderer.Dispatcher.InvokeAsync(() => { });

        PostService.Verify(s => s.UpdatePostAsync(It.IsAny<UpdatePostDto>()), Times.Never);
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
