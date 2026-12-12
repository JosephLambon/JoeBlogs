using JoeBlogs.Application.Exceptions;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Repositories;

public class TagRepository : ITagRepository
{
    private readonly IDbContextFactory<BlogDbContext> _factory;

    public TagRepository(IDbContextFactory<BlogDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<Tag>> GetAllAsync()
    {
        await using var context = await _factory.CreateDbContextAsync();
        return await context.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<(Tag Tag, int PublishedPostCount)>> GetAllWithPublishedPostCountAsync()
    {
        await using var context = await _factory.CreateDbContextAsync();
        return await context.Tags
            .AsNoTracking()
            .Select(t => new
            {
                Tag = t,
                Count = t.PostTags.Count(pt => pt.Post.IsPublished)
            })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Tag.Name)
            .Select(x => ValueTuple.Create(x.Tag, x.Count))
            .ToListAsync();
    }

    public async Task<Tag?> GetBySlugAsync(string slug)
    {
        await using var context = await _factory.CreateDbContextAsync();
        return await context.Tags.AsNoTracking().FirstOrDefaultAsync(t => t.Slug == slug);
    }

    public async Task<bool> SlugExistsAsync(string slug)
    {
        await using var context = await _factory.CreateDbContextAsync();
        return await context.Tags.AnyAsync(t => t.Slug == slug);
    }

    public async Task<int> CountExistingAsync(IReadOnlyCollection<int> ids)
    {
        if (ids.Count == 0)
        {
            return 0;
        }

        await using var context = await _factory.CreateDbContextAsync();
        return await context.Tags.CountAsync(t => ids.Contains(t.Id));
    }

    public async Task<Tag> AddAsync(Tag tag)
    {
        await using var context = await _factory.CreateDbContextAsync();
        context.Tags.Add(tag);
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (UniqueViolation.IsOn(ex, "Tags", "Slug", "Name"))
        {
            throw new DuplicateSlugException(tag.Slug, ex);
        }
        return tag;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var context = await _factory.CreateDbContextAsync();
        // Join rows are removed by the database's ON DELETE CASCADE.
        return await context.Tags.Where(t => t.Id == id).ExecuteDeleteAsync() > 0;
    }
}
