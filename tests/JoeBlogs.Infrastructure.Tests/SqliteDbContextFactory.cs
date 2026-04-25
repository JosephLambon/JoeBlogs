using JoeBlogs.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests;

/// <summary>
/// Test implementation of IDbContextFactory that creates BlogDbContext instances
/// backed by a shared in-memory SQLite connection (same database, independent contexts).
/// </summary>
public class SqliteDbContextFactory : IDbContextFactory<BlogDbContext>, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<BlogDbContext> _options;

    public SqliteDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<BlogDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = new BlogDbContext(_options);
        context.Database.EnsureCreated();
    }

    public BlogDbContext CreateDbContext() => new(_options);

    public void Dispose() => _connection.Dispose();
}
