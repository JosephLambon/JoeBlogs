namespace JoeBlogs.Application.DTOs;

/// <summary>
/// A post loaded for editing: the form's values, plus its slug once first publication
/// has frozen it (see <c>Post.IsSlugFrozen</c>), so the editor can show the URL readers
/// use; <c>null</c> while the slug still follows the title. Kept out of the form so it is
/// never submitted nor counted as an unsaved change.
/// </summary>
public sealed record PostForEditDto(UpdatePostDto Form, string? FrozenSlug);
