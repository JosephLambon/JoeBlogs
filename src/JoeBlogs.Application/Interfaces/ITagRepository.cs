using JoeBlogs.Domain.Entities;

namespace JoeBlogs.Application.Interfaces;

public interface ITagRepository
{
    Task<IReadOnlyList<Tag>> GetAllAsync();
    Task<IReadOnlyList<(Tag Tag, int PublishedPostCount)>> GetAllWithPublishedPostCountAsync();
    Task<Tag?> GetBySlugAsync(string slug);
    Task<bool> SlugExistsAsync(string slug);

    /// <summary>How many of the given (distinct) tag ids exist, in one query.</summary>
    Task<int> CountExistingAsync(IReadOnlyCollection<int> ids);

    Task<Tag> AddAsync(Tag tag);

    /// <summary>Deletes a tag (its post links cascade). Returns false if it did not exist.</summary>
    Task<bool> DeleteAsync(int id);
}
