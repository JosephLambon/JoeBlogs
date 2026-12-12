using Bunit;
using FluentAssertions;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Web.Components.Blog;

namespace JoeBlogs.Web.Tests.Components;

public class TagCloudTests : BunitContext
{
    [Fact]
    public void TagCloud_RendersAllTags()
    {
        var tags = new List<TagDto>
        {
            new() { Name = "C#", Slug = "csharp", PostCount = 5 },
            new() { Name = "Blazor", Slug = "blazor", PostCount = 3 },
            new() { Name = ".NET", Slug = "dotnet", PostCount = 1 }
        };

        var cut = Render<TagCloud>(p => p.Add(c => c.Tags, tags));

        cut.FindAll(".jb-tag-link").Should().HaveCount(3);
    }

    [Fact]
    public void TagCloud_TagLinksPointToTagPage()
    {
        var tags = new List<TagDto>
        {
            new() { Name = "C#", Slug = "csharp", PostCount = 2 }
        };

        var cut = Render<TagCloud>(p => p.Add(c => c.Tags, tags));

        var link = cut.Find(".jb-tag-link");
        link.GetAttribute("href").Should().Be("/tag/csharp");
    }

    [Fact]
    public void TagCloud_ShowsPostCounts()
    {
        var tags = new List<TagDto>
        {
            new() { Name = "Blazor", Slug = "blazor", PostCount = 7 }
        };

        var cut = Render<TagCloud>(p => p.Add(c => c.Tags, tags));

        cut.Find(".jb-tag-count").TextContent.Should().Be("7");
    }

    [Fact]
    public void TagCloud_AppliesFrequencyBasedFontSize()
    {
        var tags = new List<TagDto>
        {
            new() { Name = "Small", Slug = "small", PostCount = 1 },
            new() { Name = "Large", Slug = "large", PostCount = 10 }
        };

        var cut = Render<TagCloud>(p => p.Add(c => c.Tags, tags));

        var links = cut.FindAll(".jb-tag-link");
        var smallStyle = links[0].GetAttribute("style");
        var largeStyle = links[1].GetAttribute("style");

        smallStyle.Should().Contain("0.85em");
        largeStyle.Should().Contain("1.25em");
    }

    [Fact]
    public void TagCloud_EqualCounts_UsesUniformSize()
    {
        var tags = new List<TagDto>
        {
            new() { Name = "A", Slug = "a", PostCount = 3 },
            new() { Name = "B", Slug = "b", PostCount = 3 }
        };

        var cut = Render<TagCloud>(p => p.Add(c => c.Tags, tags));

        var links = cut.FindAll(".jb-tag-link");
        links[0].GetAttribute("style").Should().Contain("1em");
        links[1].GetAttribute("style").Should().Contain("1em");
    }

    [Fact]
    public void TagCloud_UnusedTags_DoNotShiftTheScale()
    {
        var tags = new List<TagDto>
        {
            new() { Name = "Unused", Slug = "unused", PostCount = 0 },
            new() { Name = "Small", Slug = "small", PostCount = 1 },
            new() { Name = "Large", Slug = "large", PostCount = 3 }
        };

        var cut = Render<TagCloud>(p => p.Add(c => c.Tags, tags));

        var links = cut.FindAll(".jb-tag-link");
        links.Should().HaveCount(2);
        links[0].GetAttribute("style").Should().Contain("0.85em");
        links[1].GetAttribute("style").Should().Contain("1.25em");
    }
}
