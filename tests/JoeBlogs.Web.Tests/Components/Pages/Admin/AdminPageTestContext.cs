using Bunit;
using FluentValidation;
using JoeBlogs.Application;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Application.Validation;
using JoeBlogs.Web.Features;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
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

    /// <summary>
    /// The <c>Features:SideBySidePreview</c> flag. Every admin test states it: off here,
    /// on in the tests of the side-by-side editor. Read when the editor renders.
    /// </summary>
    protected bool SideBySidePreview { get; set; } = false;

    protected AdminPageTestContext()
    {
        Services.AddSingleton(PostService.Object);
        Services.AddSingleton(TagService.Object);
        Services.AddSingleton(new Mock<ITagRepository>(MockBehavior.Strict).Object);
        Services.AddValidatorsFromAssemblyContaining<CreatePostDtoValidator>();
        Services.Configure<FeatureOptions>(o => o.SideBySidePreview = SideBySidePreview);
        // The side-by-side editor imports its scroll-sync module; bUnit has no browser to run it.
        JSInterop.Mode = JSRuntimeMode.Loose;

        this.AddAuthorization().SetAuthorized("admin@example.com");
    }

    protected string CurrentUri => Services.GetRequiredService<NavigationManager>().Uri;

    protected static IReadOnlyDictionary<string, string[]> Errors(string property, string message) =>
        new Dictionary<string, string[]> { [property] = new[] { message } };

    protected static ServiceResult<T> Invalid<T>(string property, string message) where T : class =>
        ServiceResult<T>.Invalid(Errors(property, message));
}
