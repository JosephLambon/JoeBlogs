using Bunit;
using FluentValidation;
using JoeBlogs.Application;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Application.Validation;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

/// <summary>
/// bUnit context for admin pages: an authorised admin, mocked application
/// services, and the real validators (whose default rule set never touches the
/// repository, so a bare repository mock is enough).
/// </summary>
public abstract class AdminPageTestContext : BunitContext
{
    protected Mock<IPostService> PostService { get; } = new();
    protected Mock<ITagService> TagService { get; } = new();
    /// <summary>Drives the post editor's auto-save timer.</summary>
    protected FakeTimeProvider Clock { get; } = new();

    protected AdminPageTestContext()
    {
        Services.AddSingleton(PostService.Object);
        Services.AddSingleton(TagService.Object);
        Services.AddSingleton<TimeProvider>(Clock);
        Services.AddSingleton(new Mock<ITagRepository>(MockBehavior.Strict).Object);
        Services.AddValidatorsFromAssemblyContaining<CreatePostDtoValidator>();
        // The post editor imports its scroll-sync module; bUnit has no browser to run it.
        JSInterop.Mode = JSRuntimeMode.Loose;

        this.AddAuthorization().SetAuthorized("admin@example.com");
    }

    protected string CurrentUri => Services.GetRequiredService<NavigationManager>().Uri;

    protected static IReadOnlyDictionary<string, string[]> Errors(string property, string message) =>
        new Dictionary<string, string[]> { [property] = new[] { message } };

    protected static ServiceResult<T> Invalid<T>(string property, string message) where T : class =>
        ServiceResult<T>.Invalid(Errors(property, message));
}
