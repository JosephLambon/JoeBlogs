using FluentAssertions;
using JoeBlogs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Postgres;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Postgres")]
public class MigrationTests(PostgresFixture db)
{
    [Fact]
    public async Task Migrations_apply_cleanly_and_leave_nothing_pending()
    {
        await using var context = db.CreateDbContext();

        (await context.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
    }

    [Fact]
    public void Model_has_no_changes_missing_from_the_migrations()
    {
        using var context = db.CreateDbContext();

        context.Database.HasPendingModelChanges().Should().BeFalse(
            "every model change needs a migration (dotnet ef migrations add ...)");
    }

    [Fact]
    public async Task Seeder_runs_against_the_migrated_schema()
    {
        await db.ResetAsync();
        await using (var context = db.CreateDbContext())
        {
            await DatabaseSeeder.SeedAsync(context);
        }

        await using var verify = db.CreateDbContext();
        (await verify.Posts.CountAsync()).Should().BeGreaterThan(0);
    }
}
