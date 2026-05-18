using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Services;
using JoeBlogs.Infrastructure.Data;
using JoeBlogs.Infrastructure.Repositories;
using JoeBlogs.Web.Authorization;
using JoeBlogs.Web.Components;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Database
builder.Services.AddDbContextFactory<BlogDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("BlogDb")));

// Repositories
builder.Services.AddScoped<IPostRepository, PostRepository>();
builder.Services.AddScoped<ITagRepository, TagRepository>();

// Services
builder.Services.AddScoped<PostService>();
builder.Services.AddScoped<TagService>();

// Authentication (Microsoft Entra ID via OpenID Connect)
builder.Services
    .AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));

// Cookie auth handler issues the Forbid → redirect for failed authorization.
// Send those redirects to our Blazor /admin/access-denied page instead of the
// generic Microsoft.Identity.Web.UI controller.
builder.Services.Configure<CookieAuthenticationOptions>(
    CookieAuthenticationDefaults.AuthenticationScheme,
    options => options.AccessDeniedPath = "/admin/access-denied");

builder.Services.AddControllersWithViews()
    .AddMicrosoftIdentityUI();

// Authorization (admin email allow-list policy)
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection("Admin"));
builder.Services.AddSingleton<IAuthorizationHandler, EmailAllowListHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.Requirements.Add(new EmailAllowListRequirement());
    });
});

builder.Services.AddCascadingAuthenticationState();

// Behind Azure Container Apps the ingress terminates TLS and forwards the
// request as HTTP with X-Forwarded-Proto: https. Honour those headers so the
// app knows the original scheme — otherwise UseHttpsRedirection loops, OIDC
// builds http:// redirect URIs, and SignalR negotiates the wrong scheme.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // The Container Apps proxy is not in the default known-proxy list.
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

// Apply EF Core migrations on every startup (all environments) so the first
// Azure/Neon deploy creates the schema. MigrateAsync (not EnsureCreated) keeps
// the schema versioned. Seeding is dev-only: DatabaseSeeder wipes-and-reseeds
// when counts drop below expected, which would destroy owner-authored posts on
// a production cold start.
{
    var factory = app.Services.GetRequiredService<IDbContextFactory<BlogDbContext>>();
    using var db = factory.CreateDbContext();
    await db.Database.MigrateAsync();
    if (!app.Environment.IsProduction())
        await DatabaseSeeder.SeedAsync(db);
}

// Must run before any middleware that inspects scheme/host (HTTPS redirect,
// auth, SignalR). Sets HttpContext.Request.Scheme from X-Forwarded-Proto.
app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapControllers(); // Microsoft.Identity.Web.UI sign-in/sign-out endpoints

app.Run();
