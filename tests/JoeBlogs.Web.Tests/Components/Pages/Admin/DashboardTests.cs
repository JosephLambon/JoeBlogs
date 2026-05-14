using Bunit;
using FluentAssertions;
using JoeBlogs.Web.Components.Pages.Admin;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

public class DashboardTests : BunitContext
{
    [Fact]
    public void Dashboard_renders_welcome_when_user_is_authorized_admin()
    {
        var authContext = this.AddAuthorization();
        authContext.SetAuthorized("admin@example.com");

        var cut = Render<Dashboard>();

        cut.Markup.Should().Contain("Welcome");
        cut.Markup.Should().Contain("admin@example.com");
    }

    [Fact]
    public void Dashboard_does_not_render_welcome_when_anonymous()
    {
        this.AddAuthorization();

        var cut = Render<Dashboard>();

        cut.Markup.Should().NotContain("Welcome");
    }

    [Fact]
    public void Dashboard_renders_admin_dashboard_heading()
    {
        var authContext = this.AddAuthorization();
        authContext.SetAuthorized("admin@example.com");

        var cut = Render<Dashboard>();

        cut.Find("h1").TextContent.Should().Be("Admin dashboard");
    }

    [Fact]
    public void Dashboard_renders_link_to_manage_posts_when_authorized()
    {
        var authContext = this.AddAuthorization();
        authContext.SetAuthorized("admin@example.com");

        var cut = Render<Dashboard>();

        var link = cut.FindAll("a")
            .FirstOrDefault(a => a.GetAttribute("href") == "/admin/posts");
        link.Should().NotBeNull();
        link!.TextContent.Should().Be("Manage posts");
    }

    [Fact]
    public void Dashboard_renders_link_to_manage_tags_when_authorized()
    {
        var authContext = this.AddAuthorization();
        authContext.SetAuthorized("admin@example.com");

        var cut = Render<Dashboard>();

        var link = cut.FindAll("a")
            .FirstOrDefault(a => a.GetAttribute("href") == "/admin/tags");
        link.Should().NotBeNull();
        link!.TextContent.Should().Be("Manage tags");
    }

    [Fact]
    public void Dashboard_renders_signout_link_when_authorized()
    {
        var authContext = this.AddAuthorization();
        authContext.SetAuthorized("admin@example.com");

        var cut = Render<Dashboard>();

        var signout = cut.Find("a.jb-signout");
        signout.GetAttribute("href").Should().Be("/MicrosoftIdentity/Account/SignOut");
    }
}
