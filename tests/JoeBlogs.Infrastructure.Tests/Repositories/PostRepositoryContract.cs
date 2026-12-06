using FluentAssertions;
using JoeBlogs.Application.Exceptions;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Infrastructure.Data;
using JoeBlogs.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Repositories;

/// <summary>
/// Behaviour every <see cref="PostRepository"/> must show, run once against
/// SQLite (fast, no Docker) and once against real PostgreSQL.
/// </summary>
public abstract class PostRepositoryContract : IAsyncLifetime
{
    private static readonly DateTime T0 = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);

    protected abstract IDbContextFactory<BlogDbContext> Factory { get; }

    protected virtual Task ResetAsync() => Task.CompletedTask;

    public Task InitializeAsync() => ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private PostRepository Repository => new(Factory);

    private static Post NewPost(string slug, bool published = false, DateTime? publishedAt = null, DateTime? createdAt = null) => new()
    {
        Title = slug,
        Slug = slug,
        Content = $"Content for {slug}",
        IsPublished = published,
        PublishedAt = published ? publishedAt ?? T0 : publishedAt,
        CreatedAt = createdAt ?? T0,
        UpdatedAt = createdAt ?? T0
    };

    private async Task<Tag[]> SeedTagsAsync(params string[] slugs)
    {
        await using var context = Factory.CreateDbContext();
        var tags = slugs.Select(s => new Tag { Name = s, Slug = s, CreatedAt = T0 }).ToArray();
        context.Tags.AddRange(tags);
        await context.SaveChangesAsync();
        return tags;
    }

    private async Task SeedAsync(params Post[] posts)
    {
        await using var context = Factory.CreateDbContext();
        context.Posts.AddRange(posts);
        await context.SaveChangesAsync();
    }

    private async Task LinkAsync(Post post, params Tag[] tags)
    {
        await using var context = Factory.CreateDbContext();
        context.PostTags.AddRange(tags.Select(t => new PostTag { PostId = post.Id, TagId = t.Id }));
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task GetByIdAsync_returns_post_with_tags_or_null()
    {
        var tags = await SeedTagsAsync("blazor");
        var post = NewPost("p");
        await SeedAsync(post);
        await LinkAsync(post, tags);

        var found = await Repository.GetByIdAsync(post.Id);

        found!.PostTags.Should().ContainSingle(pt => pt.Tag.Slug == "blazor");
        (await Repository.GetByIdAsync(9999)).Should().BeNull();
    }

    [Fact]
    public async Task GetPublishedBySlugAsync_hides_drafts()
    {
        await SeedAsync(NewPost("live", published: true), NewPost("draft"));

        (await Repository.GetPublishedBySlugAsync("live")).Should().NotBeNull();
        (await Repository.GetPublishedBySlugAsync("draft")).Should().BeNull();
        (await Repository.GetPublishedBySlugAsync("missing")).Should().BeNull();
    }

    [Fact]
    public async Task GetPublishedNeighboursAsync_finds_adjacent_published_posts_skipping_drafts()
    {
        var oldest = NewPost("oldest", true, T0.AddDays(-2));
        var older = NewPost("older", true, T0.AddDays(-1));
        var current = NewPost("current", true, T0);
        var draft = NewPost("draft", false, T0.AddHours(1));
        var newer = NewPost("newer", true, T0.AddDays(1));
        await SeedAsync(oldest, older, current, draft, newer);

        var (olderLink, newerLink) = await Repository.GetPublishedNeighboursAsync(current);

        olderLink!.Slug.Should().Be("older");
        newerLink!.Slug.Should().Be("newer");
    }

    [Fact]
    public async Task GetPublishedNeighboursAsync_returns_nulls_at_the_ends()
    {
        var only = NewPost("only", true, T0);
        await SeedAsync(only);

        var (olderLink, newerLink) = await Repository.GetPublishedNeighboursAsync(only);

        olderLink.Should().BeNull();
        newerLink.Should().BeNull();
    }

    [Fact]
    public async Task GetPublishedNeighboursAsync_breaks_publication_time_ties_by_id()
    {
        var a = NewPost("a", true, T0);
        var b = NewPost("b", true, T0);
        var c = NewPost("c", true, T0);
        await SeedAsync(a);
        await SeedAsync(b);
        await SeedAsync(c);

        var (olderLink, newerLink) = await Repository.GetPublishedNeighboursAsync(b);

        olderLink!.Slug.Should().Be("a");
        newerLink!.Slug.Should().Be("c");
    }

    [Fact]
    public async Task GetPublishedAsync_returns_published_newest_first_with_tags()
    {
        var tags = await SeedTagsAsync("x");
        var older = NewPost("older", true, T0.AddDays(-1));
        var newer = NewPost("newer", true, T0);
        await SeedAsync(older, newer, NewPost("draft"));
        await LinkAsync(newer, tags);

        var posts = await Repository.GetPublishedAsync();

        posts.Select(p => p.Slug).Should().Equal("newer", "older");
        posts[0].PostTags.Should().ContainSingle(pt => pt.Tag.Slug == "x");
    }

    [Fact]
    public async Task GetPublishedAsync_filters_by_tag_slug_and_keeps_all_tags_of_matches()
    {
        var tags = await SeedTagsAsync("blazor", "efcore");
        var tagged = NewPost("tagged", true);
        var other = NewPost("other", true);
        var draft = NewPost("tagged-draft");
        await SeedAsync(tagged, other, draft);
        await LinkAsync(tagged, tags);
        await LinkAsync(draft, tags[0]);

        var posts = await Repository.GetPublishedAsync("blazor");

        posts.Should().ContainSingle().Which.PostTags.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAllAsync_includes_drafts_newest_created_first()
    {
        await SeedAsync(NewPost("old", createdAt: T0.AddDays(-1)), NewPost("new", true, createdAt: T0));

        (await Repository.GetAllAsync()).Select(p => p.Slug).Should().Equal("new", "old");
    }

    [Fact]
    public async Task SlugExistsAsync_can_exclude_the_post_being_edited()
    {
        var post = NewPost("taken");
        await SeedAsync(post);

        (await Repository.SlugExistsAsync("taken")).Should().BeTrue();
        (await Repository.SlugExistsAsync("taken", post.Id)).Should().BeFalse();
        (await Repository.SlugExistsAsync("free")).Should().BeFalse();
    }

    [Fact]
    public async Task AddAsync_saves_post_with_tags_and_returns_tag_names()
    {
        var tags = await SeedTagsAsync("a", "b");

        var saved = await Repository.AddAsync(NewPost("new"), new[] { tags[0].Id, tags[1].Id });

        saved.Id.Should().BeGreaterThan(0);
        saved.PostTags.Select(pt => pt.Tag.Name).Should().BeEquivalentTo("a", "b");
        (await Repository.GetByIdAsync(saved.Id))!.PostTags.Should().HaveCount(2);
    }

    [Fact]
    public async Task AddAsync_throws_for_unknown_tag_ids_and_saves_nothing()
    {
        var act = () => Repository.AddAsync(NewPost("new"), new[] { 12345 });

        await act.Should().ThrowAsync<InvalidOperationException>();
        (await Repository.GetAllAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateAsync_saves_fields_and_syncs_tags()
    {
        var tags = await SeedTagsAsync("keep", "drop", "add");
        var post = NewPost("p");
        await SeedAsync(post);
        await LinkAsync(post, tags[0], tags[1]);

        var loaded = (await Repository.GetByIdAsync(post.Id))!;
        loaded.Edit("New title", "New content", displayInFull: true, T0.AddDays(1));
        loaded.Publish(T0.AddDays(1));

        var saved = await Repository.UpdateAsync(loaded, new[] { tags[0].Id, tags[2].Id });

        saved.PostTags.Select(pt => pt.Tag.Slug).Should().BeEquivalentTo("keep", "add");
        var reloaded = (await Repository.GetByIdAsync(post.Id))!;
        reloaded.Title.Should().Be("New title");
        reloaded.Content.Should().Be("New content");
        reloaded.DisplayInFull.Should().BeTrue();
        reloaded.IsPublished.Should().BeTrue();
        reloaded.PostTags.Select(pt => pt.Tag.Slug).Should().BeEquivalentTo("keep", "add");
    }

    [Fact]
    public async Task UpdateAsync_can_clear_all_tags()
    {
        var tags = await SeedTagsAsync("a");
        var post = NewPost("p");
        await SeedAsync(post);
        await LinkAsync(post, tags);

        var saved = await Repository.UpdateAsync((await Repository.GetByIdAsync(post.Id))!, Array.Empty<int>());

        saved.PostTags.Should().BeEmpty();
        (await Repository.GetByIdAsync(post.Id))!.PostTags.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_removes_post_and_its_tag_links_but_not_tags()
    {
        var tags = await SeedTagsAsync("a");
        var post = NewPost("p");
        await SeedAsync(post);
        await LinkAsync(post, tags);

        (await Repository.DeleteAsync(post.Id)).Should().BeTrue();
        (await Repository.DeleteAsync(post.Id)).Should().BeFalse();

        await using var context = Factory.CreateDbContext();
        (await context.PostTags.CountAsync()).Should().Be(0);
        (await context.Tags.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Database_rejects_duplicate_post_slugs()
    {
        await SeedAsync(NewPost("dup"));

        var act = () => SeedAsync(NewPost("dup"));

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task AddAsync_reports_a_slug_clash_as_DuplicateSlugException()
    {
        await SeedAsync(NewPost("taken"));

        var act = () => Repository.AddAsync(NewPost("taken"), Array.Empty<int>());

        (await act.Should().ThrowAsync<DuplicateSlugException>()).Which.Slug.Should().Be("taken");
    }

    [Fact]
    public async Task UpdateAsync_reports_a_slug_clash_as_DuplicateSlugException()
    {
        await SeedAsync(NewPost("taken"), NewPost("mine"));
        var mine = (await Repository.GetAllAsync()).Single(p => p.Slug == "mine");
        mine.ChangeSlug("taken");

        var act = () => Repository.UpdateAsync(mine, Array.Empty<int>());

        await act.Should().ThrowAsync<DuplicateSlugException>();
    }
}
