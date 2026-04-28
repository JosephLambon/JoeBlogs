using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace JoeBlogs.Web.Authorization;

public class EmailAllowListHandler : AuthorizationHandler<EmailAllowListRequirement>
{
    private static readonly string[] EmailClaimTypes =
    {
        ClaimTypes.Email,
        "preferred_username",
        "upn"
    };

    private readonly IOptionsMonitor<AdminOptions> _options;

    public EmailAllowListHandler(IOptionsMonitor<AdminOptions> options)
    {
        _options = options;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        EmailAllowListRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        var email = GetEmail(context.User);
        if (string.IsNullOrWhiteSpace(email))
        {
            return Task.CompletedTask;
        }

        var allowed = _options.CurrentValue.AllowedEmails ?? Array.Empty<string>();
        if (allowed.Any(a => string.Equals(a, email, StringComparison.OrdinalIgnoreCase)))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }

    private static string? GetEmail(ClaimsPrincipal user)
    {
        foreach (var claimType in EmailClaimTypes)
        {
            var value = user.FindFirst(claimType)?.Value;
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }
        return null;
    }
}
