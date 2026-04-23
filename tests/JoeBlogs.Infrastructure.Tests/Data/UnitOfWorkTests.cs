using FluentAssertions;
using JoeBlogs.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Data;

public class UnitOfWorkTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly BlogDbContext _context;

    public UnitOfWorkTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<BlogDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new BlogDbContext(options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_Persist_Changes()
    {
        var unitOfWork = new UnitOfWork(_context);

        _context.Tags.Add(new Core.Models.Tag
        {
            Name = "Test",
            Slug = "test",
            CreatedAt = DateTime.UtcNow
        });

        var result = await unitOfWork.SaveChangesAsync();

        result.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_Return_Zero_When_No_Changes()
    {
        var unitOfWork = new UnitOfWork(_context);

        var result = await unitOfWork.SaveChangesAsync();

        result.Should().Be(0);
    }
}
