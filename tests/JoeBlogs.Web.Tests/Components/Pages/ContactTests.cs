using Bunit;
using FluentAssertions;
using JoeBlogs.Web.Components.Pages;

namespace JoeBlogs.Web.Tests.Components.Pages;

public class ContactTests : BunitContext
{
    [Fact]
    public void Renders_card_stage_with_engraved_classic_card()
    {
        var cut = Render<Contact>();

        cut.Find(".card-stage").Should().NotBeNull();
        cut.Find(".card.cc1").Should().NotBeNull();
    }

    [Fact]
    public void Card_shows_JL_monogram_with_est_year()
    {
        var cut = Render<Contact>();

        var mono = cut.Find(".card.cc1 .mono");
        mono.TextContent.Should().Contain("JL");
        mono.TextContent.Should().Contain("est.");
    }

    [Fact]
    public void Card_shows_name_and_role()
    {
        var cut = Render<Contact>();

        cut.Find(".card.cc1 .name").TextContent.Trim().Should().Be("Joe Lambon");
        cut.Find(".card.cc1 .role").TextContent.Should().Contain("Software Engineer");
    }

    [Fact]
    public void Card_lists_email_github_linkedin_in_order()
    {
        var cut = Render<Contact>();

        var keys = cut.FindAll(".card.cc1 .lines .k");
        keys.Should().HaveCount(3);
        keys[0].TextContent.Trim().Should().Be("email");
        keys[1].TextContent.Trim().Should().Be("github");
        keys[2].TextContent.Trim().Should().Be("linkedin");
    }

    [Fact]
    public void Email_link_has_mailto_href()
    {
        var cut = Render<Contact>();

        var anchors = cut.FindAll(".card.cc1 .lines a");
        anchors[0].GetAttribute("href").Should().StartWith("mailto:");
    }

    [Fact]
    public void Github_and_linkedin_have_external_https_hrefs()
    {
        var cut = Render<Contact>();

        var anchors = cut.FindAll(".card.cc1 .lines a");
        anchors[1].GetAttribute("href").Should().Contain("github.com");
        anchors[2].GetAttribute("href").Should().Contain("linkedin.com");
    }

    [Fact]
    public void Renders_card_caption_below_card()
    {
        var cut = Render<Contact>();

        cut.Find(".card-caption").Should().NotBeNull();
    }

    [Fact]
    public void Page_has_route_contact()
    {
        var routeAttr = typeof(Contact).GetCustomAttributes(typeof(Microsoft.AspNetCore.Components.RouteAttribute), false);
        routeAttr.Should().NotBeEmpty();
        ((Microsoft.AspNetCore.Components.RouteAttribute)routeAttr[0]).Template.Should().Be("/contact");
    }
}
