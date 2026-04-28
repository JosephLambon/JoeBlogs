using Bunit;
using FluentAssertions;
using JoeBlogs.Web.Components.Layout;

namespace JoeBlogs.Web.Tests.Components.Layout;

public class LoginDisplayTests : BunitContext
{
    [Fact]
    public void LoginDisplay_anonymous_shows_signin_link()
    {
        this.AddAuthorization();

        var cut = Render<LoginDisplay>();

        var link = cut.Find("a.jb-signin");
        link.GetAttribute("href").Should().Be("/MicrosoftIdentity/Account/SignIn");
        link.TextContent.Should().Be("sign in");
        cut.FindAll("a.jb-signout").Should().BeEmpty();
    }

    [Fact]
    public void LoginDisplay_authenticated_shows_username_and_signout_link()
    {
        var authContext = this.AddAuthorization();
        authContext.SetAuthorized("admin@example.com");

        var cut = Render<LoginDisplay>();

        cut.Find(".jb-user").TextContent.Should().Contain("admin@example.com");
        var signout = cut.Find("a.jb-signout");
        signout.GetAttribute("href").Should().Be("/MicrosoftIdentity/Account/SignOut");
        signout.TextContent.Should().Be("sign out");
        cut.FindAll("a.jb-signin").Should().BeEmpty();
    }
}
