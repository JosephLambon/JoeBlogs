using JoeBlogs.Infrastructure.Data;
using JoeBlogs.Infrastructure.Tests.Postgres;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Repositories;

public sealed class SqlitePostRepositoryTests : PostRepositoryContract, IDisposable
{
    private readonly SqliteDbContextFactory _factory = new();
    protected override IDbContextFactory<BlogDbContext> Factory => _factory;
    public void Dispose() => _factory.Dispose();
}

public sealed class SqliteTagRepositoryTests : TagRepositoryContract, IDisposable
{
    private readonly SqliteDbContextFactory _factory = new();
    protected override IDbContextFactory<BlogDbContext> Factory => _factory;
    public void Dispose() => _factory.Dispose();
}

[Collection(PostgresCollection.Name)]
[Trait("Category", "Postgres")]
public sealed class PostgresPostRepositoryTests(PostgresFixture db) : PostRepositoryContract
{
    protected override IDbContextFactory<BlogDbContext> Factory => db;
    protected override Task ResetAsync() => db.ResetAsync();
}

[Collection(PostgresCollection.Name)]
[Trait("Category", "Postgres")]
public sealed class PostgresTagRepositoryTests(PostgresFixture db) : TagRepositoryContract
{
    protected override IDbContextFactory<BlogDbContext> Factory => db;
    protected override Task ResetAsync() => db.ResetAsync();
}
