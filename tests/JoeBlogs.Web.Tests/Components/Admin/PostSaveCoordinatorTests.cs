using FluentAssertions;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Web.Components.Admin;

namespace JoeBlogs.Web.Tests.Components.Admin;

public class PostSaveCoordinatorTests
{
    private static UpdatePostDto Draft() => new() { Id = 1, Title = "T", Content = "C", TagIds = [1, 2] };

    private static Task Succeeds(SaveAttempt attempt)
    {
        attempt.MarkSaved();
        return Task.CompletedTask;
    }

    private static Task Fails(SaveAttempt _) => Task.CompletedTask;

    [Fact]
    public void Starts_with_the_loaded_values_saved()
    {
        var sut = new PostSaveCoordinator(Draft());

        sut.HasUnsavedChanges.Should().BeFalse();
        sut.HasSaved.Should().BeFalse();
    }

    [Fact]
    public void Any_field_change_counts_as_unsaved_and_typing_it_back_clears_it()
    {
        var form = Draft();
        var sut = new PostSaveCoordinator(form);

        form.DisplayInFull = true;
        sut.HasUnsavedChanges.Should().BeTrue();

        form.DisplayInFull = false;
        sut.HasUnsavedChanges.Should().BeFalse();
    }

    [Fact]
    public void Tag_order_does_not_count_as_a_change()
    {
        var form = Draft();
        var sut = new PostSaveCoordinator(form);

        form.TagIds.Reverse();
        sut.HasUnsavedChanges.Should().BeFalse();

        form.TagIds.Add(3);
        sut.HasUnsavedChanges.Should().BeTrue();
    }

    [Fact]
    public async Task A_successful_save_marks_the_submitted_values_saved()
    {
        var form = Draft();
        var sut = new PostSaveCoordinator(form);
        form.Title = "New";

        await sut.SaveAsync(Succeeds, () => true);

        sut.HasUnsavedChanges.Should().BeFalse();
        sut.HasSaved.Should().BeTrue();
    }

    [Fact]
    public async Task Edits_typed_while_a_save_runs_stay_unsaved()
    {
        var form = Draft();
        var sut = new PostSaveCoordinator(form);
        form.Title = "Saved";

        await sut.SaveAsync(attempt => { form.Title = "Typed meanwhile"; attempt.MarkSaved(); return Task.CompletedTask; }, () => true);

        sut.HasUnsavedChanges.Should().BeTrue();
    }

    [Fact]
    public async Task A_failed_save_leaves_changes_unsaved_and_stops_auto_save_until_the_next_edit()
    {
        var form = Draft();
        var sut = new PostSaveCoordinator(form);
        form.Title = "Rejected";

        await sut.SaveAsync(Fails, () => true);

        sut.HasUnsavedChanges.Should().BeTrue();
        sut.ShouldAutoSave.Should().BeFalse();

        form.Title = "Rejected, edited";
        sut.ShouldAutoSave.Should().BeTrue();
    }

    [Fact]
    public void Auto_save_is_only_for_unsaved_drafts()
    {
        var form = Draft();
        var sut = new PostSaveCoordinator(form);
        sut.ShouldAutoSave.Should().BeFalse(); // nothing to save

        form.Title = "Edited";
        sut.ShouldAutoSave.Should().BeTrue();

        form.IsPublished = true; // publishing needs a deliberate save
        sut.ShouldAutoSave.Should().BeFalse();
    }

    [Fact]
    public void Auto_save_never_touches_a_published_post()
    {
        var form = Draft();
        form.IsPublished = true;
        var sut = new PostSaveCoordinator(form);

        form.IsPublished = false; // unpublishing
        form.Title = "Edited";

        sut.ShouldAutoSave.Should().BeFalse();
    }

    [Fact]
    public async Task A_save_asked_for_during_a_save_runs_next_with_the_latest_values()
    {
        var form = Draft();
        var sut = new PostSaveCoordinator(form);
        var gate = new TaskCompletionSource();
        var submittedTitles = new List<string>();
        Func<SaveAttempt, Task> save = async attempt =>
        {
            submittedTitles.Add(form.Title);
            if (submittedTitles.Count == 1)
            {
                await gate.Task;
            }
            attempt.MarkSaved();
        };
        form.Title = "First";

        var first = sut.SaveAsync(save, () => true);
        sut.ShouldAutoSave.Should().BeFalse(); // one save at a time
        form.Title = "Second";
        await sut.SaveAsync(save, () => true); // queued behind the first
        gate.SetResult();
        await first;

        submittedTitles.Should().Equal("First", "Second");
        sut.HasUnsavedChanges.Should().BeFalse();
    }

    [Fact]
    public async Task A_queued_save_is_dropped_when_it_may_no_longer_run()
    {
        var form = Draft();
        var sut = new PostSaveCoordinator(form);
        var gate = new TaskCompletionSource();
        var saves = 0;
        Func<SaveAttempt, Task> save = async attempt => { saves++; await gate.Task; attempt.MarkSaved(); };
        form.Title = "First";

        var first = sut.SaveAsync(save, () => true);
        form.Title = "Second";
        await sut.SaveAsync(save, () => false); // the queued request's own guard decides
        gate.SetResult();
        await first;

        saves.Should().Be(1);
        sut.HasUnsavedChanges.Should().BeTrue();
    }
}
