namespace JoeBlogs.Application.DTOs;

public class UpdatePostDto : PostInputDto
{
    public int Id { get; set; }

    /// <summary>
    /// The post's slug once it is frozen by first publication (see <c>Post.IsSlugFrozen</c>),
    /// so the editor can show the URL readers use; <c>null</c> while the slug still follows
    /// the title. Read-only for the form: <c>UpdatePostAsync</c> ignores it.
    /// </summary>
    public string? FrozenSlug { get; set; }
}
