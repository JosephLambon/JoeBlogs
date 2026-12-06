using Bunit;
using FluentAssertions;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Web.Components.Blog;

namespace JoeBlogs.Web.Tests.Components;

public class TagPillTests : BunitContext
{
    [Fact]
    public void TagPill_RendersLinkWithCorrectHref()
    {
        var tag = new TagDto { Name = "C#", Slug = "csharp", PostCount = 5 };

        var cut = Render<TagPill>(p => p.Add(c => c.Tag, tag));

        var link = cut.Find("a");
        link.GetAttribute("href").Should().Be("/tag/csharp");
        link.TextContent.Should().Be("C#");
    }

    [Fact]
    public void TagPill_HasCssClass()
    {
        var tag = new TagDto { Name = "Blazor", Slug = "blazor" };

        var cut = Render<TagPill>(p => p.Add(c => c.Tag, tag));

        cut.Find("a").ClassList.Should().Contain("jb-tag");
    }
}
