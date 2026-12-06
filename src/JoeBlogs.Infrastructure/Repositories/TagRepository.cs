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

    public async Task<Tag?> GetByIdAsync(int id)
    {
        using var context = _factory.CreateDbContext();
        return await context.Tags
            .AsNoTracking()
            .Include(t => t.PostTags)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<Tag?> GetBySlugAsync(string slug)
    {
        using var context = _factory.CreateDbContext();
        return await context.Tags
            .AsNoTracking()
            .Include(t => t.PostTags)
            .FirstOrDefaultAsync(t => t.Slug == slug);
    }

    public async Task<Tag?> GetByNameAsync(string name)
    {
        using var context = _factory.CreateDbContext();
        return await context.Tags
            .AsNoTracking()
            .Include(t => t.PostTags)
            .FirstOrDefaultAsync(t => t.Name == name);
    }

    public async Task<IReadOnlyList<Tag>> GetAllAsync()
    {
        using var context = _factory.CreateDbContext();
        return await context.Tags
            .AsNoTracking()
            .Include(t => t.PostTags)
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<(Tag Tag, int PublishedPostCount)>> GetAllWithPublishedPostCountAsync()
    {
        using var context = _factory.CreateDbContext();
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

    public async Task<Tag> AddAsync(Tag tag)
    {
        using var context = _factory.CreateDbContext();
        await context.Tags.AddAsync(tag);
        await context.SaveChangesAsync();
        return tag;
    }

    public async Task UpdateAsync(Tag tag)
    {
        using var context = _factory.CreateDbContext();
        context.Tags.Attach(tag);
        context.Entry(tag).State = EntityState.Modified;
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Tag tag)
    {
        using var context = _factory.CreateDbContext();
        context.Tags.Attach(tag);
        context.Tags.Remove(tag);
        await context.SaveChangesAsync();
    }
}
