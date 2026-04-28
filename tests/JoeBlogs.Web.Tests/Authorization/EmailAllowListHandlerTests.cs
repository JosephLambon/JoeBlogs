using System.Security.Claims;
using FluentAssertions;
using JoeBlogs.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Moq;

namespace JoeBlogs.Web.Tests.Authorization;

public class EmailAllowListHandlerTests
{
    private readonly EmailAllowListRequirement _requirement = new();

    [Fact]
    public async Task Authorises_when_email_claim_is_in_allow_list()
    {
        var handler = CreateHandler("admin@example.com");
        var context = CreateContext(new Claim(ClaimTypes.Email, "admin@example.com"));

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeTrue();
    }

    [Fact]
    public async Task Authorises_when_preferred_username_is_in_allow_list()
    {
        var handler = CreateHandler("admin@example.com");
        var context = CreateContext(new Claim("preferred_username", "admin@example.com"));

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeTrue();
    }

    [Fact]
    public async Task Authorises_when_upn_is_in_allow_list()
    {
        var handler = CreateHandler("admin@example.com");
        var context = CreateContext(new Claim("upn", "admin@example.com"));

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeTrue();
    }

    [Fact]
    public async Task Authorises_case_insensitively()
    {
        var handler = CreateHandler("Admin@Example.com");
        var context = CreateContext(new Claim(ClaimTypes.Email, "ADMIN@example.COM"));

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeTrue();
    }

    [Fact]
    public async Task Denies_when_email_not_in_allow_list()
    {
        var handler = CreateHandler("admin@example.com");
        var context = CreateContext(new Claim(ClaimTypes.Email, "intruder@example.com"));

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task Denies_when_no_email_claim_present()
    {
        var handler = CreateHandler("admin@example.com");
        var context = CreateContext(new Claim(ClaimTypes.Name, "Admin User"));

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task Denies_when_allow_list_is_empty()
    {
        var handler = CreateHandler();
        var context = CreateContext(new Claim(ClaimTypes.Email, "admin@example.com"));

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task Denies_when_user_is_unauthenticated()
    {
        var handler = CreateHandler("admin@example.com");
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        var context = new AuthorizationHandlerContext(new[] { _requirement }, anonymous, resource: null);

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeFalse();
    }

    private EmailAllowListHandler CreateHandler(params string[] allowedEmails)
    {
        var options = new Mock<IOptionsMonitor<AdminOptions>>();
        options.Setup(o => o.CurrentValue).Returns(new AdminOptions { AllowedEmails = allowedEmails });
        return new EmailAllowListHandler(options.Object);
    }

    private AuthorizationHandlerContext CreateContext(params Claim[] claims)
    {
        var identity = new ClaimsIdentity(claims, authenticationType: "Test");
        var principal = new ClaimsPrincipal(identity);
        return new AuthorizationHandlerContext(new[] { _requirement }, principal, resource: null);
    }
}
