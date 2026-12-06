using FluentAssertions;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Domain.Rules;

namespace JoeBlogs.Domain.Tests.Entities;

public class PostTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime T1 = T0.AddHours(1);

    [Fact]
    public void PostType_is_Short_when_content_is_at_or_below_threshold()
    {
        var post = new Post { Content = new string('a', PostRules.LongPostThreshold) };

        post.PostType.Should().Be(PostType.Short);
    }

    [Fact]
    public void PostType_is_Long_when_content_exceeds_threshold()
    {
        var post = new Post { Content = new string('a', PostRules.LongPostThreshold + 1) };

        post.PostType.Should().Be(PostType.Long);
    }

    [Fact]
    public void PostType_is_Short_when_content_is_empty()
    {
        new Post { Content = string.Empty }.PostType.Should().Be(PostType.Short);
    }

    [Fact]
    public void DisplayInFull_defaults_to_false()
    {
        new Post().DisplayInFull.Should().BeFalse();
    }

    [Fact]
    public void Create_draft_sets_fields_and_leaves_it_unpublished()
    {
        var post = Post.Create("Title", "title", "Body", displayInFull: true, now: T0);

        post.Title.Should().Be("Title");
        post.Slug.Should().Be("title");
        post.Content.Should().Be("Body");
        post.DisplayInFull.Should().BeTrue();
        post.IsPublished.Should().BeFalse();
        post.PublishedAt.Should().BeNull();
        post.CreatedAt.Should().Be(T0);
        post.UpdatedAt.Should().Be(T0);
        post.IsSlugFrozen.Should().BeFalse();
    }

    [Fact]
    public void Publish_sets_PublishedAt_and_freezes_slug()
    {
        var post = Post.Create("Title", "title", "Body", false, T0);

        post.Publish(T1);

        post.IsPublished.Should().BeTrue();
        post.PublishedAt.Should().Be(T1);
        post.IsSlugFrozen.Should().BeTrue();
    }

    [Fact]
    public void Publish_is_a_no_op_when_already_published()
    {
        var post = Post.Create("Title", "title", "Body", false, T0);
        post.Publish(T0);

        post.Publish(T1);

        post.PublishedAt.Should().Be(T0);
    }

    [Fact]
    public void Unpublish_hides_post_but_keeps_slug_frozen()
    {
        var post = Post.Create("Title", "title", "Body", false, T0);
        post.Publish(T0);

        post.Unpublish();

        post.IsPublished.Should().BeFalse();
        post.IsSlugFrozen.Should().BeTrue();
    }

    [Fact]
    public void Republishing_after_unpublish_moves_PublishedAt_forward()
    {
        var post = Post.Create("Title", "title", "Body", false, T0);
        post.Publish(T0);
        post.Unpublish();

        post.Publish(T1);

        post.PublishedAt.Should().Be(T1);
    }

    [Fact]
    public void ChangeSlug_updates_slug_of_never_published_post()
    {
        var post = Post.Create("Title", "title", "Body", false, T0);

        post.ChangeSlug("new-title");

        post.Slug.Should().Be("new-title");
    }

    [Fact]
    public void ChangeSlug_throws_once_post_has_been_published()
    {
        var post = Post.Create("Title", "title", "Body", false, T0);
        post.Publish(T0);

        var act = () => post.ChangeSlug("new-title");

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Edit_updates_title_content_display_and_timestamp_but_not_slug()
    {
        var post = Post.Create("Title", "title", "Body", false, T0);

        post.Edit("New title", "New body", displayInFull: true, now: T1);

        post.Title.Should().Be("New title");
        post.Content.Should().Be("New body");
        post.DisplayInFull.Should().BeTrue();
        post.UpdatedAt.Should().Be(T1);
        post.CreatedAt.Should().Be(T0);
        post.Slug.Should().Be("title");
    }
}
