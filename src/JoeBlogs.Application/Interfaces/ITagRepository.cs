using JoeBlogs.Domain.Entities;

namespace JoeBlogs.Application.Interfaces;

public interface ITagRepository
{
    Task<Tag?> GetByIdAsync(int id);
    Task<Tag?> GetBySlugAsync(string slug);
    Task<Tag?> GetByNameAsync(string name);
    Task<IReadOnlyList<Tag>> GetAllAsync();
    Task<IReadOnlyList<(Tag Tag, int PublishedPostCount)>> GetAllWithPublishedPostCountAsync();
    Task<Tag> AddAsync(Tag tag);
    Task UpdateAsync(Tag tag);
    Task DeleteAsync(Tag tag);
}
