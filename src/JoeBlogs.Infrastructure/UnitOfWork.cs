using JoeBlogs.Core.Interfaces;
using JoeBlogs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure;

public class UnitOfWork : IUnitOfWork
{
    private readonly IDbContextFactory<BlogDbContext> _factory;

    public UnitOfWork(IDbContextFactory<BlogDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<int> SaveChangesAsync()
    {
        // Repositories now handle their own context lifecycle and SaveChanges.
        // This is kept for backward compatibility with service code that calls it.
        using var context = _factory.CreateDbContext();
        return await context.SaveChangesAsync();
    }
}
