using JoeBlogs.Application.DTOs;
using JoeBlogs.Domain.Entities;

namespace JoeBlogs.Application.Interfaces;

public interface IPostRepository
{
    /// <summary>A post with its tags loaded (any publication state).</summary>
    Task<Post?> GetByIdAsync(int id);

    /// <summary>A published post with its tags loaded; null for drafts.</summary>
    Task<Post?> GetPublishedBySlugAsync(string slug);

    /// <summary>The published posts immediately older and newer than <paramref name="post"/>.</summary>
    Task<(PostNavLinkDto? Older, PostNavLinkDto? Newer)> GetPublishedNeighboursAsync(Post post);

    /// <summary>Published posts with tags, newest first; optionally only those carrying a tag.</summary>
    Task<IReadOnlyList<Post>> GetPublishedAsync(string? tagSlug = null);

    /// <summary>All posts with tags, newest created first.</summary>
    Task<IReadOnlyList<Post>> GetAllAsync();

    Task<bool> SlugExistsAsync(string slug, int? excludingPostId = null);

    /// <summary>
    /// Inserts a new post linked to exactly <paramref name="tagIds"/> and returns it
    /// with tags loaded. Throws if any tag id does not exist.
    /// </summary>
    Task<Post> AddAsync(Post post, IReadOnlyCollection<int> tagIds);

    /// <summary>
    /// Saves an existing post's fields, syncs its tags to exactly <paramref name="tagIds"/>,
    /// and returns it with tags loaded. Throws if any tag id does not exist.
    /// </summary>
    Task<Post> UpdateAsync(Post post, IReadOnlyCollection<int> tagIds);

    /// <summary>Deletes a post (its tag links cascade). Returns false if it did not exist.</summary>
    Task<bool> DeleteAsync(int id);
}
