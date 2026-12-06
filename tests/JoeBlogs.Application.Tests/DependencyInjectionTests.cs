using FluentAssertions;
using FluentValidation;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace JoeBlogs.Application.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_registers_services_validators_and_clock()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Mock.Of<IPostRepository>());
        services.AddSingleton(Mock.Of<ITagRepository>());

        services.AddApplication();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IPostService>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<ITagService>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IValidator<CreatePostDto>>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IValidator<UpdatePostDto>>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IValidator<CreateTagDto>>().Should().NotBeNull();
        provider.GetRequiredService<TimeProvider>().Should().BeSameAs(TimeProvider.System);
    }
}
