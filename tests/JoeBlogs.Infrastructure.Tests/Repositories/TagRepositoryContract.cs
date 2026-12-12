using FluentAssertions;
using JoeBlogs.Application.Exceptions;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Infrastructure.Data;
using JoeBlogs.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Repositories;

/// <summary>Behaviour every <see cref="TagRepository"/> must show, on SQLite and PostgreSQL.</summary>
public abstract class TagRepositoryContract : IAsyncLifetime
{
    private static readonly DateTime T0 = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);

    protected abstract IDbContextFactory<BlogDbContext> Factory { get; }

    protected virtual Task ResetAsync() => Task.CompletedTask;

    public Task InitializeAsync() => ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private TagRepository Repository => new(Factory);

    private async Task<Tag[]> SeedTagsAsync(params string[] names)
    {
        await using var context = Factory.CreateDbContext();
        var tags = names.Select(n => new Tag { Name = n, Slug = n.ToLowerInvariant(), CreatedAt = T0 }).ToArray();
        context.Tags.AddRange(tags);
        await context.SaveChangesAsync();
        return tags;
    }

    [Fact]
    public async Task GetAllAsync_orders_by_name()
    {
        await SeedTagsAsync("charlie", "alpha", "bravo");

        (await Repository.GetAllAsync()).Select(t => t.Name).Should().Equal("alpha", "bravo", "charlie");
    }

    [Fact]
    public async Task GetAllWithPublishedPostCountAsync_counts_only_published_posts()
    {
        var tags = await SeedTagsAsync("a", "b");
        await using (var context = Factory.CreateDbContext())
        {
            var published = new Post { Title = "p", Slug = "p", Content = "c", IsPublished = true, PublishedAt = T0, CreatedAt = T0, UpdatedAt = T0 };
            var draft = new Post { Title = "d", Slug = "d", Content = "c", CreatedAt = T0, UpdatedAt = T0 };
            context.Posts.AddRange(published, draft);
            await context.SaveChangesAsync();
            context.PostTags.AddRange(
                new PostTag { PostId = published.Id, TagId = tags[0].Id },
                new PostTag { PostId = draft.Id, TagId = tags[0].Id },
                new PostTag { PostId = draft.Id, TagId = tags[1].Id });
            await context.SaveChangesAsync();
        }

        var counts = await Repository.GetAllWithPublishedPostCountAsync();

        counts.Should().HaveCount(2);
        counts.Single(c => c.Tag.Name == "a").PublishedPostCount.Should().Be(1);
        counts.Single(c => c.Tag.Name == "b").PublishedPostCount.Should().Be(0);
    }

    [Fact]
    public async Task SlugExistsAsync_matches_exact_slug()
    {
        await SeedTagsAsync("Blazor");

        (await Repository.SlugExistsAsync("blazor")).Should().BeTrue();
        (await Repository.SlugExistsAsync("blaz")).Should().BeFalse();
    }

    [Fact]
    public async Task GetBySlugAsync_returns_the_tag_or_null()
    {
        await SeedTagsAsync("Blazor");

        (await Repository.GetBySlugAsync("blazor"))!.Name.Should().Be("Blazor");
        (await Repository.GetBySlugAsync("blaz")).Should().BeNull();
    }

    [Fact]
    public async Task CountExistingAsync_counts_known_ids_in_one_call()
    {
        var tags = await SeedTagsAsync("a", "b");

        (await Repository.CountExistingAsync(new[] { tags[0].Id, tags[1].Id, 9999 })).Should().Be(2);
        (await Repository.CountExistingAsync(Array.Empty<int>())).Should().Be(0);
    }

    [Fact]
    public async Task AddAsync_assigns_id()
    {
        var tag = await Repository.AddAsync(Tag.Create("New", "new", T0));

        tag.Id.Should().BeGreaterThan(0);
        (await Repository.SlugExistsAsync("new")).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_removes_tag_and_its_post_links()
    {
        var tags = await SeedTagsAsync("a");
        await using (var context = Factory.CreateDbContext())
        {
            var post = new Post { Title = "p", Slug = "p", Content = "c", CreatedAt = T0, UpdatedAt = T0 };
            context.Posts.Add(post);
            await context.SaveChangesAsync();
            context.PostTags.Add(new PostTag { PostId = post.Id, TagId = tags[0].Id });
            await context.SaveChangesAsync();
        }

        (await Repository.DeleteAsync(tags[0].Id)).Should().BeTrue();
        (await Repository.DeleteAsync(tags[0].Id)).Should().BeFalse();

        await using var verify = Factory.CreateDbContext();
        (await verify.PostTags.CountAsync()).Should().Be(0);
        (await verify.Posts.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task AddAsync_reports_a_tag_slug_clash_as_DuplicateSlugException()
    {
        await SeedTagsAsync("dup");

        var act = () => Repository.AddAsync(Tag.Create("Dup!", "dup", T0));

        await act.Should().ThrowAsync<DuplicateSlugException>();
    }

    [Fact]
    public async Task AddAsync_reports_a_tag_name_clash_as_DuplicateSlugException()
    {
        await SeedTagsAsync("Same");

        var act = () => Repository.AddAsync(Tag.Create("Same", "different-slug", T0));

        await act.Should().ThrowAsync<DuplicateSlugException>();
    }
}
