using JoeBlogs.Application.Interfaces;
using JoeBlogs.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace JoeBlogs.Application;

public static class DependencyInjection
{
    /// <summary>Registers the application layer: use-case services.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IPostService, PostService>();
        services.AddScoped<ITagService, TagService>();
        return services;
    }
}
