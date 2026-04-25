using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Models;
using JoeBlogs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Repositories;

public class TagRepository : ITagRepository
{
    private readonly BlogDbContext _context;

    public TagRepository(BlogDbContext context)
    {
        _context = context;
    }

    public async Task<Tag?> GetByIdAsync(int id)
    {
        return await _context.Tags
            .AsNoTracking()
            .Include(t => t.PostTags)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<Tag?> GetBySlugAsync(string slug)
    {
        return await _context.Tags
            .AsNoTracking()
            .Include(t => t.PostTags)
            .FirstOrDefaultAsync(t => t.Slug == slug);
    }

    public async Task<Tag?> GetByNameAsync(string name)
    {
        return await _context.Tags
            .AsNoTracking()
            .Include(t => t.PostTags)
            .FirstOrDefaultAsync(t => t.Name == name);
    }

    public async Task<IReadOnlyList<Tag>> GetAllAsync()
    {
        return await _context.Tags
            .AsNoTracking()
            .Include(t => t.PostTags)
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<(Tag Tag, int PublishedPostCount)>> GetAllWithPublishedPostCountAsync()
    {
        return await _context.Tags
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
        await _context.Tags.AddAsync(tag);
        return tag;
    }

    public Task UpdateAsync(Tag tag)
    {
        _context.Tags.Update(tag);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Tag tag)
    {
        _context.Tags.Remove(tag);
        return Task.CompletedTask;
    }
}
