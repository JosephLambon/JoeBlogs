using JoeBlogs.Domain.Entities;

namespace JoeBlogs.Application.Interfaces;

public interface IPostRepository
{
    Task<Post?> GetByIdAsync(int id);
    Task<Post?> GetBySlugAsync(string slug);
    Task<IReadOnlyList<Post>> GetAllPublishedAsync();
    Task<IReadOnlyList<Post>> GetPublishedByTagAsync(string tagSlug);
    Task<IReadOnlyList<Post>> GetAllAsync();
    Task<Post> AddAsync(Post post);
    Task UpdateAsync(Post post);
    Task DeleteAsync(Post post);
}
