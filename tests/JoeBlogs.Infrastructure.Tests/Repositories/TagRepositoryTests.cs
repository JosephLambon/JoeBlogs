using FluentAssertions;
using JoeBlogs.Core.Models;
using JoeBlogs.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Repositories;

public class TagRepositoryTests : IDisposable
{
    private readonly SqliteDbContextFactory _factory;
    private readonly TagRepository _repository;

    public TagRepositoryTests()
    {
        _factory = new SqliteDbContextFactory();
        _repository = new TagRepository(_factory);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    private Tag CreateTag(string name, string slug)
    {
        return new Tag { Name = name, Slug = slug, CreatedAt = DateTime.UtcNow };
    }

    private async Task SeedTagsAsync(params Tag[] tags)
    {
        using var context = _factory.CreateDbContext();
        context.Tags.AddRange(tags);
        await context.SaveChangesAsync();
    }

    // --- GetByIdAsync ---

    [Fact]
    public async Task GetByIdAsync_Should_Return_Tag_When_Found()
    {
        var tag = CreateTag("CSharp", "csharp");
        await SeedTagsAsync(tag);

        var result = await _repository.GetByIdAsync(tag.Id);

        result.Should().NotBeNull();
        result!.Name.Should().Be("CSharp");
    }

    [Fact]
    public async Task GetByIdAsync_Should_Return_Null_When_Not_Found()
    {
        var result = await _repository.GetByIdAsync(999);

        result.Should().BeNull();
    }

    // --- GetBySlugAsync ---

    [Fact]
    public async Task GetBySlugAsync_Should_Return_Tag_When_Found()
    {
        var tag = CreateTag("CSharp", "csharp");
        await SeedTagsAsync(tag);

        var result = await _repository.GetBySlugAsync("csharp");

        result.Should().NotBeNull();
        result!.Name.Should().Be("CSharp");
    }

    [Fact]
    public async Task GetBySlugAsync_Should_Return_Null_When_Not_Found()
    {
        var result = await _repository.GetBySlugAsync("nonexistent");

        result.Should().BeNull();
    }

    // --- GetByNameAsync ---

    [Fact]
    public async Task GetByNameAsync_Should_Return_Tag_When_Found()
    {
        var tag = CreateTag("CSharp", "csharp");
        await SeedTagsAsync(tag);

        var result = await _repository.GetByNameAsync("CSharp");

        result.Should().NotBeNull();
        result!.Slug.Should().Be("csharp");
    }

    [Fact]
    public async Task GetByNameAsync_Should_Return_Null_When_Not_Found()
    {
        var result = await _repository.GetByNameAsync("Nonexistent");

        result.Should().BeNull();
    }

    // --- GetAllAsync ---

    [Fact]
    public async Task GetAllAsync_Should_Return_All_Tags()
    {
        await SeedTagsAsync(
            CreateTag("CSharp", "csharp"),
            CreateTag("Blazor", "blazor")
        );

        var result = await _repository.GetAllAsync();

        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAllAsync_Should_Order_By_Name()
    {
        await SeedTagsAsync(
            CreateTag("Blazor", "blazor"),
            CreateTag("ASP.NET", "aspnet"),
            CreateTag("CSharp", "csharp")
        );

        var result = await _repository.GetAllAsync();

        result.First().Name.Should().Be("ASP.NET");
        result.Last().Name.Should().Be("CSharp");
    }

    [Fact]
    public async Task GetAllAsync_Should_Return_Empty_When_No_Tags()
    {
        var result = await _repository.GetAllAsync();

        result.Should().BeEmpty();
    }

    // --- GetAllWithPublishedPostCountAsync ---

    [Fact]
    public async Task GetAllWithPublishedPostCountAsync_Should_Return_Tags_With_Counts()
    {
        using var context = _factory.CreateDbContext();
        var tag = CreateTag("CSharp", "csharp");
        var post = new Post
        {
            Title = "Test", Slug = "test", Content = "c", Summary = "s",
            IsPublished = true, PublishedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        post.PostTags.Add(new PostTag { Post = post, Tag = tag });
        context.Posts.Add(post);
        await context.SaveChangesAsync();

        var result = await _repository.GetAllWithPublishedPostCountAsync();

        result.Should().HaveCount(1);
        result.First().PublishedPostCount.Should().Be(1);
    }

    // --- AddAsync ---

    [Fact]
    public async Task AddAsync_Should_Add_Tag_To_Database()
    {
        var tag = CreateTag("CSharp", "csharp");

        var result = await _repository.AddAsync(tag);

        result.Id.Should().BeGreaterThan(0);
        using var context = _factory.CreateDbContext();
        var saved = await context.Tags.FindAsync(result.Id);
        saved.Should().NotBeNull();
        saved!.Name.Should().Be("CSharp");
    }

    // --- UpdateAsync ---

    [Fact]
    public async Task UpdateAsync_Should_Update_Tag_In_Database()
    {
        var tag = CreateTag("CSharp", "csharp");
        await SeedTagsAsync(tag);

        tag.Name = "C#";
        await _repository.UpdateAsync(tag);

        using var context = _factory.CreateDbContext();
        var saved = await context.Tags.FindAsync(tag.Id);
        saved!.Name.Should().Be("C#");
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_Should_Remove_Tag_From_Database()
    {
        var tag = CreateTag("CSharp", "csharp");
        await SeedTagsAsync(tag);

        await _repository.DeleteAsync(tag);

        using var context = _factory.CreateDbContext();
        var saved = await context.Tags.FindAsync(tag.Id);
        saved.Should().BeNull();
    }
}
