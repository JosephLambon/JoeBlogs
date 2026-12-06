using JoeBlogs.Application.Interfaces;
using JoeBlogs.Domain.Entities;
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

    public async Task UpdateAsync(Post incoming)
    {
        using var context = _factory.CreateDbContext();

        var tracked = await context.Posts
            .Include(p => p.PostTags)
            .FirstOrDefaultAsync(p => p.Id == incoming.Id);
        if (tracked is null) return;

        tracked.Title = incoming.Title;
        tracked.Slug = incoming.Slug;
        tracked.Content = incoming.Content;
        tracked.DisplayInFull = incoming.DisplayInFull;
        tracked.IsPublished = incoming.IsPublished;
        tracked.PublishedAt = incoming.PublishedAt;
        tracked.UpdatedAt = incoming.UpdatedAt;

        var desired = incoming.PostTags.Select(pt => pt.TagId).ToHashSet();
        var current = tracked.PostTags.Select(pt => pt.TagId).ToHashSet();

        foreach (var pt in tracked.PostTags.Where(pt => !desired.Contains(pt.TagId)).ToList())
        {
            tracked.PostTags.Remove(pt);
        }

        foreach (var tagId in desired.Except(current))
        {
            tracked.PostTags.Add(new PostTag { PostId = tracked.Id, TagId = tagId });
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
