using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Models;
using JoeBlogs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Repositories;

public class PostRepository : IPostRepository
{
    private readonly IDbContextFactory<BlogDbContext> _factory;

    public PostRepository(IDbContextFactory<BlogDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<Post?> GetByIdAsync(int id)
    {
        using var context = _factory.CreateDbContext();
        return await context.Posts
            .AsNoTracking()
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Post?> GetBySlugAsync(string slug)
    {
        using var context = _factory.CreateDbContext();
        return await context.Posts
            .AsNoTracking()
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .FirstOrDefaultAsync(p => p.Slug == slug);
    }

    public async Task<IReadOnlyList<Post>> GetAllPublishedAsync()
    {
        using var context = _factory.CreateDbContext();
        return await context.Posts
            .AsNoTracking()
            .Where(p => p.IsPublished)
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .OrderByDescending(p => p.PublishedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Post>> GetPublishedByTagAsync(string tagSlug)
    {
        using var context = _factory.CreateDbContext();
        return await context.Posts
            .AsNoTracking()
            .Where(p => p.IsPublished && p.PostTags.Any(pt => pt.Tag.Slug == tagSlug))
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .OrderByDescending(p => p.PublishedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Post>> GetAllAsync()
    {
        using var context = _factory.CreateDbContext();
        return await context.Posts
            .AsNoTracking()
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<Post> AddAsync(Post post)
    {
        using var context = _factory.CreateDbContext();
        await context.Posts.AddAsync(post);
        await context.SaveChangesAsync();
        return post;
    }

    public async Task UpdateAsync(Post post)
    {
        using var context = _factory.CreateDbContext();

        // Remove existing PostTags for this post
        var existingPostTags = await context.PostTags
            .Where(pt => pt.PostId == post.Id)
            .ToListAsync();
        context.PostTags.RemoveRange(existingPostTags);

        // Attach post as modified
        context.Posts.Attach(post);
        context.Entry(post).State = EntityState.Modified;

        // Add new PostTags
        foreach (var pt in post.PostTags)
        {
            context.Entry(pt).State = EntityState.Added;
        }

        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Post post)
    {
        using var context = _factory.CreateDbContext();
        context.Posts.Attach(post);
        context.Posts.Remove(post);
        await context.SaveChangesAsync();
    }
}
