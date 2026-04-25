using FluentAssertions;
using JoeBlogs.Core.Models;
using JoeBlogs.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Repositories;

public class PostRepositoryTests : IDisposable
{
    private readonly SqliteDbContextFactory _factory;
    private readonly PostRepository _repository;

    public PostRepositoryTests()
    {
        _factory = new SqliteDbContextFactory();
        _repository = new PostRepository(_factory);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    private Post CreatePost(string title, string slug, bool isPublished = false, DateTime? publishedAt = null)
    {
        return new Post
        {
            Title = title,
            Slug = slug,
            Content = $"Content for {title}",
            Summary = $"Summary for {title}",
            IsPublished = isPublished,
            PublishedAt = publishedAt,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    private Tag CreateTag(string name, string slug)
    {
        return new Tag { Name = name, Slug = slug, CreatedAt = DateTime.UtcNow };
    }

    private async Task SeedAsync(params Post[] posts)
    {
        using var context = _factory.CreateDbContext();
        context.Posts.AddRange(posts);
        await context.SaveChangesAsync();
    }

    // --- GetByIdAsync ---

    [Fact]
    public async Task GetByIdAsync_Should_Return_Post_When_Found()
    {
        var post = CreatePost("Test Post", "test-post");
        await SeedAsync(post);

        var result = await _repository.GetByIdAsync(post.Id);

        result.Should().NotBeNull();
        result!.Title.Should().Be("Test Post");
    }

    [Fact]
    public async Task GetByIdAsync_Should_Return_Null_When_Not_Found()
    {
        var result = await _repository.GetByIdAsync(999);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_Should_Include_PostTags_And_Tags()
    {
        var post = CreatePost("Test Post", "test-post");
        var tag = CreateTag("CSharp", "csharp");
        post.PostTags.Add(new PostTag { Post = post, Tag = tag });
        await SeedAsync(post);

        var result = await _repository.GetByIdAsync(post.Id);

        result.Should().NotBeNull();
        result!.PostTags.Should().HaveCount(1);
        result.PostTags.First().Tag.Name.Should().Be("CSharp");
    }

    // --- GetBySlugAsync ---

    [Fact]
    public async Task GetBySlugAsync_Should_Return_Post_When_Found()
    {
        var post = CreatePost("Test Post", "test-post");
        await SeedAsync(post);

        var result = await _repository.GetBySlugAsync("test-post");

        result.Should().NotBeNull();
        result!.Title.Should().Be("Test Post");
    }

    [Fact]
    public async Task GetBySlugAsync_Should_Return_Null_When_Not_Found()
    {
        var result = await _repository.GetBySlugAsync("nonexistent");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetBySlugAsync_Should_Include_PostTags_And_Tags()
    {
        var post = CreatePost("Test Post", "test-post");
        var tag = CreateTag("CSharp", "csharp");
        post.PostTags.Add(new PostTag { Post = post, Tag = tag });
        await SeedAsync(post);

        var result = await _repository.GetBySlugAsync("test-post");

        result.Should().NotBeNull();
        result!.PostTags.Should().HaveCount(1);
    }

    // --- GetAllPublishedAsync ---

    [Fact]
    public async Task GetAllPublishedAsync_Should_Return_Only_Published_Posts()
    {
        var published = CreatePost("Published", "published", true, DateTime.UtcNow);
        var draft = CreatePost("Draft", "draft", false);
        await SeedAsync(published, draft);

        var result = await _repository.GetAllPublishedAsync();

        result.Should().HaveCount(1);
        result.First().Title.Should().Be("Published");
    }

    [Fact]
    public async Task GetAllPublishedAsync_Should_Order_By_PublishedAt_Descending()
    {
        var older = CreatePost("Older", "older", true, DateTime.UtcNow.AddDays(-2));
        var newer = CreatePost("Newer", "newer", true, DateTime.UtcNow.AddDays(-1));
        await SeedAsync(older, newer);

        var result = await _repository.GetAllPublishedAsync();

        result.Should().HaveCount(2);
        result.First().Title.Should().Be("Newer");
    }

    [Fact]
    public async Task GetAllPublishedAsync_Should_Include_Tags()
    {
        var post = CreatePost("Published", "published", true, DateTime.UtcNow);
        var tag = CreateTag("CSharp", "csharp");
        post.PostTags.Add(new PostTag { Post = post, Tag = tag });
        await SeedAsync(post);

        var result = await _repository.GetAllPublishedAsync();

        result.First().PostTags.Should().HaveCount(1);
    }

    // --- GetPublishedByTagAsync ---

    [Fact]
    public async Task GetPublishedByTagAsync_Should_Return_Published_Posts_With_Tag()
    {
        var tag = CreateTag("CSharp", "csharp");
        var otherTag = CreateTag("Blazor", "blazor");

        var postWithTag = CreatePost("CSharp Post", "csharp-post", true, DateTime.UtcNow);
        postWithTag.PostTags.Add(new PostTag { Post = postWithTag, Tag = tag });

        var postWithoutTag = CreatePost("Other Post", "other-post", true, DateTime.UtcNow);
        postWithoutTag.PostTags.Add(new PostTag { Post = postWithoutTag, Tag = otherTag });

        var draftWithTag = CreatePost("Draft", "draft", false);
        draftWithTag.PostTags.Add(new PostTag { Post = draftWithTag, Tag = tag });

        await SeedAsync(postWithTag, postWithoutTag, draftWithTag);

        var result = await _repository.GetPublishedByTagAsync("csharp");

        result.Should().HaveCount(1);
        result.First().Title.Should().Be("CSharp Post");
    }

    // --- GetAllAsync ---

    [Fact]
    public async Task GetAllAsync_Should_Return_All_Posts()
    {
        var published = CreatePost("Published", "published", true, DateTime.UtcNow);
        var draft = CreatePost("Draft", "draft", false);
        await SeedAsync(published, draft);

        var result = await _repository.GetAllAsync();

        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAllAsync_Should_Order_By_CreatedAt_Descending()
    {
        var older = CreatePost("Older", "older");
        older.CreatedAt = DateTime.UtcNow.AddDays(-2);
        var newer = CreatePost("Newer", "newer");
        newer.CreatedAt = DateTime.UtcNow.AddDays(-1);
        await SeedAsync(older, newer);

        var result = await _repository.GetAllAsync();

        result.First().Title.Should().Be("Newer");
    }

    // --- AddAsync ---

    [Fact]
    public async Task AddAsync_Should_Add_Post_To_Database()
    {
        var post = CreatePost("New Post", "new-post");

        var result = await _repository.AddAsync(post);

        result.Id.Should().BeGreaterThan(0);
        using var context = _factory.CreateDbContext();
        var saved = await context.Posts.FindAsync(result.Id);
        saved.Should().NotBeNull();
        saved!.Title.Should().Be("New Post");
    }

    // --- UpdateAsync ---

    [Fact]
    public async Task UpdateAsync_Should_Update_Post_In_Database()
    {
        var post = CreatePost("Original", "original");
        await SeedAsync(post);

        post.Title = "Updated";
        await _repository.UpdateAsync(post);

        using var context = _factory.CreateDbContext();
        var saved = await context.Posts.FindAsync(post.Id);
        saved!.Title.Should().Be("Updated");
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_Should_Remove_Post_From_Database()
    {
        var post = CreatePost("To Delete", "to-delete");
        await SeedAsync(post);

        await _repository.DeleteAsync(post);

        using var context = _factory.CreateDbContext();
        var saved = await context.Posts.FindAsync(post.Id);
        saved.Should().BeNull();
    }
}
