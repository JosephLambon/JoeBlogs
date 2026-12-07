using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace JoeBlogs.E2E.Tests.Infrastructure;

/// <summary>
/// Hosts the real JoeBlogs.Web app (its own <c>Program.cs</c> pipeline) on Kestrel
/// so a real browser can drive it. Only three things differ from production, all
/// confined to this test project:
/// <list type="bullet">
/// <item>the database is a throwaway PostgreSQL container;</item>
/// <item>the clock is a <see cref="TestClock"/> so publish dates are deterministic;</item>
/// <item>Entra ID is replaced at its edges: the OIDC handler is given a static, fake
/// identity-provider configuration (no network), and a test-only endpoint issues the
/// app's real authentication cookie for a chosen email. Everything after sign-in —
/// cookie authentication, the <c>AdminOnly</c> email allow-list policy and the
/// access-denied redirect — is the production code.</item>
/// </list>
/// </summary>
public sealed class BlogAppFactory : WebApplicationFactory<Program>
{
    /// <summary>Path of the test-only sign-in endpoint. Never exists outside this test host.</summary>
    public const string SignInPath = "/e2e-test/sign-in";

    /// <summary>The fake identity provider's authorize endpoint (never contacted).</summary>
    public const string FakeAuthorizeEndpoint = "https://idp.e2e.invalid/oauth2/v2.0/authorize";

    /// <summary>The fake identity provider's sign-out endpoint (never contacted).</summary>
    public const string FakeEndSessionEndpoint = "https://idp.e2e.invalid/oauth2/v2.0/logout";

    public const string AdminEmail = "admin@e2e.invalid";

    private readonly string _connectionString;

    public BlogAppFactory(string connectionString, TestClock clock)
    {
        _connectionString = connectionString;
        Clock = clock;
        UseKestrel(options => options.Listen(IPAddress.Loopback, 0));
    }

    public TestClock Clock { get; }

    /// <summary>The app's feature flags; every test starts with them all off (<see cref="BlogAppFixture.ResetAsync"/>).</summary>
    public TestFeatureFlags Features { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not Development: no sample-data seeding, production error handling.
        builder.UseEnvironment("E2E");
        builder.UseStaticWebAssets();

        builder.UseSetting("ConnectionStrings:BlogDb", _connectionString);
        // Clearly fake values: the OIDC handler needs them to build a challenge.
        builder.UseSetting("AzureAd:Instance", "https://idp.e2e.invalid/");
        builder.UseSetting("AzureAd:Domain", "e2e.invalid");
        builder.UseSetting("AzureAd:TenantId", "00000000-0000-0000-0000-000000000000");
        builder.UseSetting("AzureAd:ClientId", "00000000-0000-0000-0000-000000000001");
        builder.UseSetting("Admin:AllowedEmails:0", AdminEmail);
        builder.ConfigureAppConfiguration(config => config.Add(Features));

        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));

            // Keep test keys in memory rather than in the developer's key ring.
            services.AddDataProtection().UseEphemeralDataProtectionProvider();

            // Static IdP metadata so a challenge never fetches anything from the network.
            services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration
                {
                    Issuer = "https://idp.e2e.invalid/",
                    AuthorizationEndpoint = FakeAuthorizeEndpoint,
                    EndSessionEndpoint = FakeEndSessionEndpoint,
                };
                options.Configuration = configuration;
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            });

            services.AddSingleton<IStartupFilter, TestSignInStartupFilter>();
        });
    }

    /// <summary>
    /// Stands in for the Entra ID round trip: signs the browser in with the app's real
    /// cookie scheme, carrying the claims Entra would send (<c>name</c>,
    /// <c>preferred_username</c>).
    /// </summary>
    private sealed class TestSignInStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            // Not app.Map: that would set PathBase and scope the auth cookie to this path.
            app.Use(async (context, nextMiddleware) =>
            {
                if (!context.Request.Path.Equals(SignInPath, StringComparison.OrdinalIgnoreCase))
                {
                    await nextMiddleware();
                    return;
                }

                var email = context.Request.Query["email"].ToString();
                var identity = new ClaimsIdentity(
                    [new Claim("name", "E2E User"), new Claim("preferred_username", email)],
                    authenticationType: "e2e",
                    nameType: "name",
                    roleType: "roles");
                // Exactly what the OIDC handler does after a real Entra round trip: issue the
                // cookie and record that OpenIdConnect authenticated it. The app's default
                // scheme is OpenIdConnect, and ASP.NET Core's RemoteAuthenticationHandler only
                // accepts a cookie whose ".AuthScheme" item names it — if a framework upgrade
                // changes that, every admin test fails with a redirect to the fake IdP.
                var properties = new AuthenticationProperties();
                properties.Items[".AuthScheme"] = OpenIdConnectDefaults.AuthenticationScheme;
                await context.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties);
                context.Response.StatusCode = StatusCodes.Status204NoContent;
            });
            next(app);
        };
    }
}
