using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Exceptions;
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
        await using var context = await _factory.CreateDbContextAsync();
        return await WithTags(context.Posts.AsNoTracking())
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Post?> GetPublishedBySlugAsync(string slug)
    {
        await using var context = await _factory.CreateDbContextAsync();
        return await WithTags(context.Posts.AsNoTracking())
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsPublished);
    }

    public async Task<(PostNavLinkDto? Older, PostNavLinkDto? Newer)> GetPublishedNeighboursAsync(Post post)
    {
        if (post.PublishedAt is not { } publishedAt)
        {
            return (null, null);
        }

        await using var context = await _factory.CreateDbContextAsync();
        var published = context.Posts.AsNoTracking().Where(p => p.IsPublished && p.Id != post.Id);

        // Ties on PublishedAt are broken by Id so the ordering is total.
        var older = await published
            .Where(p => p.PublishedAt < publishedAt || (p.PublishedAt == publishedAt && p.Id < post.Id))
            .OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.Id)
            .Select(p => new PostNavLinkDto(p.Title, p.Slug))
            .FirstOrDefaultAsync();

        var newer = await published
            .Where(p => p.PublishedAt > publishedAt || (p.PublishedAt == publishedAt && p.Id > post.Id))
            .OrderBy(p => p.PublishedAt).ThenBy(p => p.Id)
            .Select(p => new PostNavLinkDto(p.Title, p.Slug))
            .FirstOrDefaultAsync();

        return (older, newer);
    }

    public async Task<IReadOnlyList<Post>> GetPublishedAsync(string? tagSlug = null)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var query = context.Posts.AsNoTracking().Where(p => p.IsPublished);
        if (tagSlug is not null)
        {
            query = query.Where(p => p.PostTags.Any(pt => pt.Tag.Slug == tagSlug));
        }

        return await WithTags(query)
            .OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.Id)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Post>> GetAllAsync()
    {
        await using var context = await _factory.CreateDbContextAsync();
        return await WithTags(context.Posts.AsNoTracking())
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<bool> SlugExistsAsync(string slug, int? excludingPostId = null)
    {
        await using var context = await _factory.CreateDbContextAsync();
        return await context.Posts.AnyAsync(p => p.Slug == slug && (excludingPostId == null || p.Id != excludingPostId));
    }

    public async Task<Post> AddAsync(Post post, IReadOnlyCollection<int> tagIds)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var tags = await LoadTagsAsync(context, tagIds);

        post.PostTags = tags.Select(t => new PostTag { Tag = t, TagId = t.Id }).ToList();
        context.Posts.Add(post);
        await SaveAsync(context, post.Slug);
        return post;
    }

    public async Task<Post> UpdateAsync(Post post, IReadOnlyCollection<int> tagIds)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var tags = await LoadTagsAsync(context, tagIds);

        // The incoming post may carry a detached tag graph; drop it so only the
        // post's own columns are attached. Its links are re-synced below, and EF
        // fix-up refills the collection (with Tag navigations) from tracked rows.
        post.PostTags = new List<PostTag>();
        context.Posts.Update(post);

        var desired = tags.Select(t => t.Id).ToHashSet();
        var existing = await context.PostTags.Where(pt => pt.PostId == post.Id).ToListAsync();

        context.PostTags.RemoveRange(existing.Where(pt => !desired.Contains(pt.TagId)));
        var current = existing.Select(pt => pt.TagId).ToHashSet();
        foreach (var tag in tags.Where(t => !current.Contains(t.Id)))
        {
            context.PostTags.Add(new PostTag { PostId = post.Id, Post = post, TagId = tag.Id, Tag = tag });
        }

        await SaveAsync(context, post.Slug);
        return post;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var context = await _factory.CreateDbContextAsync();
        // Join rows are removed by the database's ON DELETE CASCADE.
        return await context.Posts.Where(p => p.Id == id).ExecuteDeleteAsync() > 0;
    }

    private static async Task SaveAsync(BlogDbContext context, string slug)
    {
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (UniqueViolation.IsOn(ex, "Posts", "Slug"))
        {
            throw new DuplicateSlugException(slug, ex);
        }
    }

    private static IQueryable<Post> WithTags(IQueryable<Post> query) =>
        query.Include(p => p.PostTags).ThenInclude(pt => pt.Tag);

    /// <summary>Loads (and tracks) exactly the requested tags in one query; throws if any is missing.</summary>
    private static async Task<List<Tag>> LoadTagsAsync(BlogDbContext context, IReadOnlyCollection<int> tagIds)
    {
        var ids = tagIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new List<Tag>();
        }

        var tags = await context.Tags.Where(t => ids.Contains(t.Id)).ToListAsync();
        if (tags.Count != ids.Count)
        {
            var missing = ids.Except(tags.Select(t => t.Id));
            throw new InvalidOperationException($"Unknown tag id(s): {string.Join(", ", missing)}.");
        }
        return tags;
    }
}
