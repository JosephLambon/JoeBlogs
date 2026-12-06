using Bunit;
using FluentAssertions;
using JoeBlogs.Web.Components.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace JoeBlogs.Web.Tests.Components.Layout;

public class SiteFooterTests : BunitContext
{
    [Fact]
    public void Back_to_top_is_a_plain_link_to_the_top_of_the_current_page()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/blog/some-post?x=1");

        var cut = Render<SiteFooter>();

        var link = cut.FindAll("a").Single(a => a.TextContent.Contains("back to top"));
        link.GetAttribute("href").Should().Be("/blog/some-post?x=1#top");
        link.HasAttribute("blazor:onclick").Should().BeFalse();
    }

    [Fact]
    public void Header_carries_the_top_anchor()
    {
        Render<SiteHeader>().Find("header").Id.Should().Be("top");
    }
}
