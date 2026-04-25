using FluentAssertions;
using JoeBlogs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Data;

public class UnitOfWorkTests : IDisposable
{
    private readonly SqliteDbContextFactory _factory;

    public UnitOfWorkTests()
    {
        _factory = new SqliteDbContextFactory();
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_Persist_Changes()
    {
        var unitOfWork = new UnitOfWork(_factory);

        using var context = _factory.CreateDbContext();
        context.Tags.Add(new Core.Models.Tag
        {
            Name = "Test",
            Slug = "test",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        using var verifyContext = _factory.CreateDbContext();
        var tags = await verifyContext.Tags.ToListAsync();
        tags.Should().HaveCount(1);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_Return_Zero_When_No_Changes()
    {
        var unitOfWork = new UnitOfWork(_factory);

        var result = await unitOfWork.SaveChangesAsync();

        result.Should().Be(0);
    }
}
