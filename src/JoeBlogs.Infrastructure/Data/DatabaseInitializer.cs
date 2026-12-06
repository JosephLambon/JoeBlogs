using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace JoeBlogs.Infrastructure.Data;

public static class DatabaseInitializer
{
    /// <summary>
    /// Applies pending EF Core migrations and, when <paramref name="seedSampleData"/>
    /// is true, seeds sample data into an empty database. Callers should pass true
    /// only for the Development environment.
    /// </summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, bool seedSampleData)
    {
        var factory = services.GetRequiredService<IDbContextFactory<BlogDbContext>>();
        await using var db = await factory.CreateDbContextAsync();
        await db.Database.MigrateAsync();

        if (seedSampleData)
        {
            await DatabaseSeeder.SeedAsync(db, services.GetService<TimeProvider>());
        }
    }
}
