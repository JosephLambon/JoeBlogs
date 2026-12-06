using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace JoeBlogs.Infrastructure.Repositories;

/// <summary>Recognises unique-index violations from PostgreSQL (production) and SQLite (tests).</summary>
internal static class UniqueViolation
{
    public static bool IsOn(DbUpdateException ex, string table, params string[] columns)
    {
        if (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            return columns.Any(c => string.Equals(pg.ConstraintName, $"IX_{table}_{c}", StringComparison.Ordinal));
        }

        // SQLite: "UNIQUE constraint failed: Posts.Slug"
        var message = ex.InnerException?.Message ?? string.Empty;
        return message.Contains("UNIQUE constraint failed", StringComparison.Ordinal)
            && columns.Any(c => message.Contains($"{table}.{c}", StringComparison.Ordinal));
    }
}
