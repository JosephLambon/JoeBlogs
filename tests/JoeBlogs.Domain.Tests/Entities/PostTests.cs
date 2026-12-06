using FluentAssertions;
using JoeBlogs.Domain.Entities;

namespace JoeBlogs.Domain.Tests.Entities;

public class PostTests
{
    [Fact]
    public void PostType_is_Short_when_content_is_at_or_below_2000_chars()
    {
        var post = new Post { Content = new string('a', 2000) };

        post.PostType.Should().Be(PostType.Short);
    }

    [Fact]
    public void PostType_is_Long_when_content_exceeds_2000_chars()
    {
        var post = new Post { Content = new string('a', 2001) };

        post.PostType.Should().Be(PostType.Long);
    }

    [Fact]
    public void PostType_is_Short_when_content_is_empty()
    {
        var post = new Post { Content = string.Empty };

        post.PostType.Should().Be(PostType.Short);
    }

    [Fact]
    public void DisplayInFull_defaults_to_false()
    {
        var post = new Post();

        post.DisplayInFull.Should().BeFalse();
    }
}
