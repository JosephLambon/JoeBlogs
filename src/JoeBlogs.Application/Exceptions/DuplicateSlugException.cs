namespace JoeBlogs.Application.Exceptions;

/// <summary>
/// Thrown by a repository when a save hits the unique slug (or tag name) index,
/// e.g. because another request took the slug between the check and the insert.
/// </summary>
public sealed class DuplicateSlugException(string slug, Exception? innerException = null)
    : Exception($"The slug '{slug}' is already in use.", innerException)
{
    public string Slug { get; } = slug;
}
