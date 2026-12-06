using System.Text.RegularExpressions;
using FluentAssertions;
using JoeBlogs.E2E.Tests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace JoeBlogs.E2E.Tests;

/// <summary>Who can reach the admin area.</summary>
public sealed class AdminAccessTests(BlogAppFixture app) : E2ETest(app)
{
    [Theory]
    [InlineData("/admin/dashboard")]
    [InlineData("/admin/posts")]
    [InlineData("/admin/posts/new")]
    [InlineData("/admin/posts/edit/1")]
    [InlineData("/admin/tags")]
    public async Task Anonymous_visitor_is_sent_to_the_identity_provider_to_sign_in(string path)
    {
        await App.CreatePostAsync("Existing post", "So the edit route has a real post behind it.");
        var api = await App.NewApiAsync();

        var response = await api.GetAsync(path);

        response.Status.Should().Be(302);
        response.Headers["location"].Should().StartWith(BlogAppFactory.FakeAuthorizeEndpoint);
        await api.DisposeAsync();
    }

    [Fact]
    public async Task Signed_in_user_not_on_the_allow_list_is_shown_access_denied()
    {
        var (page, _) = await OpenAsync("/admin/posts", signedInAs: "someone.else@e2e.invalid");

        await Expect(page).ToHaveURLAsync(new Regex("/admin/access-denied"));
        await Expect(page.Locator("h1")).ToHaveTextAsync("Not authorised");
    }

    [Fact]
    public async Task Signing_out_ends_the_admin_session()
    {
        var page = await OpenAdminAsync("/admin/posts");
        var signOut = page.GetByRole(Microsoft.Playwright.AriaRole.Link, new() { Name = "sign out" });
        var href = await signOut.GetAttributeAsync("href");

        var response = await page.APIRequest.GetAsync(href!, new() { MaxRedirects = 0 });

        response.Status.Should().Be(302);
        response.Headers["location"].Should().StartWith(BlogAppFactory.FakeEndSessionEndpoint);
        var afterSignOut = await page.APIRequest.GetAsync("/admin/posts", new() { MaxRedirects = 0 });
        afterSignOut.Status.Should().Be(302);
        afterSignOut.Headers["location"].Should().StartWith(BlogAppFactory.FakeAuthorizeEndpoint);
    }
}
