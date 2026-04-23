using JoeBlogs.Core.Interfaces;
using JoeBlogs.Infrastructure.Data;

namespace JoeBlogs.Infrastructure;

public class UnitOfWork : IUnitOfWork
{
    private readonly BlogDbContext _context;

    public UnitOfWork(BlogDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }
}
