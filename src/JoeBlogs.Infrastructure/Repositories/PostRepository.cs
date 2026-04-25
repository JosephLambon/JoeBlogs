using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Models;
using JoeBlogs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Repositories;

public class PostRepository : IPostRepository
{
    private readonly BlogDbContext _context;

    public PostRepository(BlogDbContext context)
    {
        _context = context;
    }

    public async Task<Post?> GetByIdAsync(int id)
    {
        return await _context.Posts
            .AsNoTracking()
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Post?> GetBySlugAsync(string slug)
    {
        return await _context.Posts
            .AsNoTracking()
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .FirstOrDefaultAsync(p => p.Slug == slug);
    }

    public async Task<IReadOnlyList<Post>> GetAllPublishedAsync()
    {
        return await _context.Posts
            .AsNoTracking()
            .Where(p => p.IsPublished)
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .OrderByDescending(p => p.PublishedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Post>> GetPublishedByTagAsync(string tagSlug)
    {
        return await _context.Posts
            .AsNoTracking()
            .Where(p => p.IsPublished && p.PostTags.Any(pt => pt.Tag.Slug == tagSlug))
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .OrderByDescending(p => p.PublishedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Post>> GetAllAsync()
    {
        return await _context.Posts
            .AsNoTracking()
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<Post> AddAsync(Post post)
    {
        await _context.Posts.AddAsync(post);
        return post;
    }

    public Task UpdateAsync(Post post)
    {
        _context.Posts.Update(post);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Post post)
    {
        _context.Posts.Remove(post);
        return Task.CompletedTask;
    }
}
