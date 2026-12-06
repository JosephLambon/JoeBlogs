using JoeBlogs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace JoeBlogs.Infrastructure.Tests.Postgres;

/// <summary>
/// Starts one throwaway PostgreSQL container (Docker required) for the
/// "Postgres" test collection and builds the schema with the real EF Core
/// migrations, so the migrations and Postgres-specific behaviour are exercised.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime, IDbContextFactory<BlogDbContext>
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .Build();

    private DbContextOptions<BlogDbContext> _options = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        _options = new DbContextOptionsBuilder<BlogDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;

        await using var context = CreateDbContext();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public BlogDbContext CreateDbContext() => new(_options);

    public async Task ResetAsync()
    {
        await using var context = CreateDbContext();
        await context.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE \"PostTags\", \"Posts\", \"Tags\" RESTART IDENTITY CASCADE;");
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
