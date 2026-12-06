using JoeBlogs.Application.DTOs;

namespace JoeBlogs.Application.Interfaces;

public interface IPostService
{
    Task<IReadOnlyList<PostSummaryDto>> GetPublishedPostsAsync();
    Task<IReadOnlyList<PostSummaryDto>> GetPublishedPostsByTagAsync(string tagSlug);
    Task<PostDto?> GetPostBySlugAsync(string slug);
    Task<PostDto?> GetPostByIdAsync(int id);
    Task<IReadOnlyList<PostSummaryDto>> GetAllPostsAsync();
    Task<PostDto> CreatePostAsync(CreatePostDto dto);
    Task<PostDto?> UpdatePostAsync(UpdatePostDto dto);
    Task<bool> DeletePostAsync(int id);
}
