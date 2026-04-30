using Bunit;
using FluentAssertions;
using JoeBlogs.Web.Components.Layout;

namespace JoeBlogs.Web.Tests.Components.Layout;

public class BlazorErrorUITests : BunitContext
{
    [Fact]
    public void Renders_the_error_banner_div()
    {
        var cut = Render<BlazorErrorUI>();

        cut.Find("#blazor-error-ui").Should().NotBeNull();
    }

    [Fact]
    public void Banner_is_hidden_by_default_so_it_does_not_appear_until_blazor_shows_it()
    {
        var cut = Render<BlazorErrorUI>();

        var div = cut.Find("#blazor-error-ui");
        div.HasAttribute("hidden").Should().BeTrue();
    }

    [Fact]
    public void Banner_carries_the_data_nosnippet_attribute()
    {
        var cut = Render<BlazorErrorUI>();

        var div = cut.Find("#blazor-error-ui");
        div.HasAttribute("data-nosnippet").Should().BeTrue();
    }

    [Fact]
    public void Banner_renders_a_reload_link()
    {
        var cut = Render<BlazorErrorUI>();

        var link = cut.Find("#blazor-error-ui a.reload");
        link.GetAttribute("href").Should().Be(".");
    }

    [Fact]
    public void Banner_renders_a_dismiss_control()
    {
        var cut = Render<BlazorErrorUI>();

        cut.Find("#blazor-error-ui .dismiss").Should().NotBeNull();
    }
}
