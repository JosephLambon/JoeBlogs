using FluentAssertions;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Data;

public class DatabaseSeederTests : IDisposable
{
    private readonly SqliteDbContextFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task SeedAsync_populates_an_empty_database()
    {
        await using (var context = _factory.CreateDbContext())
        {
            await DatabaseSeeder.SeedAsync(context);
        }

        await using var verify = _factory.CreateDbContext();
        (await verify.Posts.CountAsync()).Should().BeGreaterThan(0);
        (await verify.Tags.CountAsync()).Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task SeedAsync_never_deletes_existing_posts()
    {
        await using (var context = _factory.CreateDbContext())
        {
            context.Posts.Add(new Post
            {
                Title = "Real post",
                Slug = "real-post",
                Content = "Owner-authored content",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        await using (var context = _factory.CreateDbContext())
        {
            await DatabaseSeeder.SeedAsync(context);
        }

        await using var verify = _factory.CreateDbContext();
        var posts = await verify.Posts.ToListAsync();
        posts.Should().ContainSingle().Which.Slug.Should().Be("real-post");
        (await verify.Tags.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task SeedAsync_never_deletes_existing_tags()
    {
        await using (var context = _factory.CreateDbContext())
        {
            context.Tags.Add(new Tag { Name = "Mine", Slug = "mine", CreatedAt = DateTime.UtcNow });
            await context.SaveChangesAsync();
        }

        await using (var context = _factory.CreateDbContext())
        {
            await DatabaseSeeder.SeedAsync(context);
        }

        await using var verify = _factory.CreateDbContext();
        (await verify.Tags.ToListAsync()).Should().ContainSingle().Which.Slug.Should().Be("mine");
        (await verify.Posts.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task SeedAsync_is_idempotent()
    {
        await using (var context = _factory.CreateDbContext())
        {
            await DatabaseSeeder.SeedAsync(context);
        }
        int postsAfterFirst;
        await using (var context = _factory.CreateDbContext())
        {
            postsAfterFirst = await context.Posts.CountAsync();
            await DatabaseSeeder.SeedAsync(context);
        }

        await using var verify = _factory.CreateDbContext();
        (await verify.Posts.CountAsync()).Should().Be(postsAfterFirst);
    }
}
