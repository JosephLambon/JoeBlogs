using JoeBlogs.Application.DTOs;

namespace JoeBlogs.Application.Interfaces;

public interface IPostService
{
    /// <summary>Published posts grouped by publication day, newest day first. Optionally filtered by tag.</summary>
    Task<IReadOnlyList<PostDayGroupDto>> GetPublishedPostsByDayAsync(string? tagSlug = null);

    /// <summary>A published post with its older/newer neighbours, or null if missing or a draft.</summary>
    Task<PublishedPostDto?> GetPublishedPostBySlugAsync(string slug);

    /// <summary>Every post (drafts included), newest first. Admin only.</summary>
    Task<IReadOnlyList<PostSummaryDto>> GetAllPostsAsync();

    /// <summary>The editable fields of a post, ready to bind to the edit form; null if missing.</summary>
    Task<UpdatePostDto?> GetPostForEditAsync(int id);

    Task<ServiceResult<PostDto>> CreatePostAsync(CreatePostDto dto);

    Task<ServiceResult<PostDto>> UpdatePostAsync(UpdatePostDto dto);

    Task<bool> DeletePostAsync(int id);
}
