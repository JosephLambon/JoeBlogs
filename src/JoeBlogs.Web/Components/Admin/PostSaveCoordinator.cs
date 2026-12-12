using JoeBlogs.Application.DTOs;

namespace JoeBlogs.Web.Components.Admin;

/// <summary>
/// Knows which of a post form's values are saved, decides when a draft may auto-save,
/// and runs saves one at a time. Plain C#: the editor supplies the save and the timer.
/// </summary>
public sealed class PostSaveCoordinator
{
    public static readonly TimeSpan AutoSaveInterval = TimeSpan.FromSeconds(5);

    private static readonly List<int> NoTags = [];

    private readonly PostInputDto _form;
    private PostInputDto _saved;
    private PostInputDto? _submitted;
    private bool _saving;
    private Func<bool>? _saveAgainIf;

    /// <param name="form">The live form model; its values when this is created count as saved.</param>
    public PostSaveCoordinator(PostInputDto form)
    {
        _form = form;
        _saved = form.Copy();
    }

    /// <summary>True once a save has succeeded.</summary>
    public bool HasSaved { get; private set; }

    // Compared by value, so an edit typed back to what was saved no longer counts as unsaved.
    public bool HasUnsavedChanges => !SameValues(_form, _saved);

    /// <summary>
    /// Only drafts: a published post's half-typed edit would go live, and publishing needs a
    /// deliberate save. Values that already failed wait for the next edit rather than retrying
    /// (and logging) every tick.
    /// </summary>
    public bool ShouldAutoSave =>
        !_saving && HasUnsavedChanges
        && (_submitted is null || !SameValues(_form, _submitted))
        && !_form.IsPublished && !_saved.IsPublished;

    /// <summary>
    /// Runs <paramref name="save"/>; the values it submitted count as saved once it calls
    /// <see cref="SaveAttempt.MarkSaved"/>. A save asked for while one is running runs next,
    /// with the latest values, if that request's <paramref name="runIfQueued"/> (e.g. "the form
    /// is still valid") still holds when its turn comes.
    /// </summary>
    public async Task SaveAsync(Func<SaveAttempt, Task> save, Func<bool> runIfQueued)
    {
        if (_saving)
        {
            _saveAgainIf = runIfQueued;
            return;
        }

        _saving = true;
        try
        {
            while (true)
            {
                // Taken before the page saves: edits typed while it awaits the database stay unsaved.
                var submitted = _form.Copy();
                _submitted = submitted;
                var attempt = new SaveAttempt();
                await save(attempt);
                if (attempt.Saved)
                {
                    // Told by the save itself, not by a later re-render, which the circuit may defer.
                    _saved = submitted;
                    HasSaved = true;
                }

                var saveAgainIf = _saveAgainIf;
                _saveAgainIf = null;
                if (saveAgainIf is null || !saveAgainIf())
                {
                    break;
                }
            }
        }
        finally
        {
            _saving = false;
        }
    }

    // Record equality covers every field but compares TagIds by reference, so both sides get the
    // same (empty) list for that check and the tag lists are then compared by contents, in any order.
    private static bool SameValues(PostInputDto a, PostInputDto b) =>
        a with { TagIds = NoTags } == b with { TagIds = NoTags }
        && a.TagIds.Order().SequenceEqual(b.TagIds.Order());
}

/// <summary>Passed to the page's save: the page marks it when the post was saved.</summary>
public sealed class SaveAttempt
{
    public bool Saved { get; private set; }
    public void MarkSaved() => Saved = true;
}
