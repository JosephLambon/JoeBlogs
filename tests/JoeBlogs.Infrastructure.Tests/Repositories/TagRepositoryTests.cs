using FluentAssertions;
using JoeBlogs.Core.Models;
using JoeBlogs.Infrastructure.Data;
using JoeBlogs.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Repositories;

public class TagRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly BlogDbContext _context;
    private readonly TagRepository _repository;

    public TagRepositoryTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<BlogDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new BlogDbContext(options);
        _context.Database.EnsureCreated();

        _repository = new TagRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private Tag CreateTag(string name, string slug)
    {
        return new Tag { Name = name, Slug = slug, CreatedAt = DateTime.UtcNow };
    }

    // --- GetByIdAsync ---

    [Fact]
    public async Task GetByIdAsync_Should_Return_Tag_When_Found()
    {
        var tag = CreateTag("CSharp", "csharp");
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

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
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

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
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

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
        _context.Tags.AddRange(
            CreateTag("CSharp", "csharp"),
            CreateTag("Blazor", "blazor")
        );
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

        var result = await _repository.GetAllAsync();

        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAllAsync_Should_Order_By_Name()
    {
        _context.Tags.AddRange(
            CreateTag("Blazor", "blazor"),
            CreateTag("ASP.NET", "aspnet"),
            CreateTag("CSharp", "csharp")
        );
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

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

    // --- AddAsync ---

    [Fact]
    public async Task AddAsync_Should_Add_Tag_To_Database()
    {
        var tag = CreateTag("CSharp", "csharp");

        var result = await _repository.AddAsync(tag);
        await _context.SaveChangesAsync();

        result.Id.Should().BeGreaterThan(0);
        var saved = await _context.Tags.FindAsync(result.Id);
        saved.Should().NotBeNull();
        saved!.Name.Should().Be("CSharp");
    }

    // --- UpdateAsync ---

    [Fact]
    public async Task UpdateAsync_Should_Update_Tag_In_Database()
    {
        var tag = CreateTag("CSharp", "csharp");
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        tag.Name = "C#";
        await _repository.UpdateAsync(tag);
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

        var saved = await _context.Tags.FindAsync(tag.Id);
        saved!.Name.Should().Be("C#");
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_Should_Remove_Tag_From_Database()
    {
        var tag = CreateTag("CSharp", "csharp");
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        await _repository.DeleteAsync(tag);
        await _context.SaveChangesAsync();

        var saved = await _context.Tags.FindAsync(tag.Id);
        saved.Should().BeNull();
    }
}
