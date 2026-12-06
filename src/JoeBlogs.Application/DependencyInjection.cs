using FluentValidation;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Application.Services;
using JoeBlogs.Application.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace JoeBlogs.Application;

public static class DependencyInjection
{
    /// <summary>Registers the application layer: use-case services, validators and the clock.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssemblyContaining<CreatePostDtoValidator>(ServiceLifetime.Scoped);
        services.AddScoped<IPostService, PostService>();
        services.AddScoped<ITagService, TagService>();
        return services;
    }
}
