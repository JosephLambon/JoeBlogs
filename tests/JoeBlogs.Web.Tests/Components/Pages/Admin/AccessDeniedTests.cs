using Bunit;
using FluentAssertions;
using JoeBlogs.Web.Components.Pages.Admin;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

public class AccessDeniedTests : BunitContext
{
    [Fact]
    public void AccessDenied_renders_heading()
    {
        var cut = Render<AccessDenied>();

        cut.Find("h1").TextContent.Should().Be("Not authorised");
    }

    [Fact]
    public void AccessDenied_renders_signout_link()
    {
        var cut = Render<AccessDenied>();

        var link = cut.Find("a");
        link.GetAttribute("href").Should().Be("/MicrosoftIdentity/Account/SignOut");
    }
}
