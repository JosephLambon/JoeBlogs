namespace JoeBlogs.Core.Interfaces;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync();
}
