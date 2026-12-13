using FluentAssertions;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Exceptions;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Application.Services;
using JoeBlogs.Application.Validation;
using JoeBlogs.Domain.Entities;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace JoeBlogs.Application.Tests.Services;

public class PostServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IPostRepository> _posts = new();
    private readonly Mock<ITagRepository> _tags = new();
    private readonly FakeTimeProvider _clock = new(Now);
    private readonly PostService _sut;

    public PostServiceTests()
    {
        _sut = new PostService(
            _posts.Object,
            new CreatePostDtoValidator(_tags.Object),
            new UpdatePostDtoValidator(_tags.Object),
            _clock);

        _posts.Setup(p => p.AddAsync(It.IsAny<Post>(), It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync((Post p, IReadOnlyCollection<int> _) => { p.Id = 1; return p; });
        _posts.Setup(p => p.UpdateAsync(It.IsAny<Post>(), It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync((Post p, IReadOnlyCollection<int> _) => p);
        _tags.Setup(t => t.CountExistingAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids) => ids.Count);
    }

    #region Reads

    [Fact]
    public async Task GetPublishedPostsByDayAsync_groups_by_publication_date_newest_first()
    {
        var day1Early = Published(1, "a", new DateTime(2026, 3, 9, 8, 0, 0, DateTimeKind.Utc));
        var day1Late = Published(2, "b", new DateTime(2026, 3, 9, 20, 0, 0, DateTimeKind.Utc));
        var day2 = Published(3, "c", new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc));
        _posts.Setup(p => p.GetPublishedAsync(null)).ReturnsAsync(new[] { day1Early, day2, day1Late });

        var groups = await _sut.GetPublishedPostsByDayAsync();

        groups.Select(g => g.Date).Should().Equal(new DateOnly(2026, 3, 10), new DateOnly(2026, 3, 9));
        groups[1].Posts.Select(p => p.Slug).Should().Equal("b", "a");
    }

    [Fact]
    public async Task GetPublishedPostsByDayAsync_passes_the_tag_filter_to_the_repository()
    {
        _posts.Setup(p => p.GetPublishedAsync("blazor")).ReturnsAsync(Array.Empty<Post>());

        var groups = await _sut.GetPublishedPostsByDayAsync("blazor");

        groups.Should().BeEmpty();
        _posts.Verify(p => p.GetPublishedAsync("blazor"), Times.Once);
    }

    [Fact]
    public async Task GetPublishedPostsByDayAsync_truncates_long_posts_and_maps_tags()
    {
        var post = Published(1, "long", Now.UtcDateTime, content: new string('a', 1500) + " " + new string('b', 1000));
        post.PostTags.Add(new PostTag { TagId = 5, Tag = new Tag { Id = 5, Name = "Blazor", Slug = "blazor" } });
        _posts.Setup(p => p.GetPublishedAsync(null)).ReturnsAsync(new[] { post });

        var summary = (await _sut.GetPublishedPostsByDayAsync()).Single().Posts.Single();

        summary.IsTruncated.Should().BeTrue();
        summary.PostType.Should().Be(PostType.Long);
        summary.Tags.Should().ContainSingle(t => t.Slug == "blazor");
    }

    [Fact]
    public async Task GetPublishedPostBySlugAsync_returns_post_with_neighbours()
    {
        var post = Published(2, "middle", Now.UtcDateTime);
        _posts.Setup(p => p.GetPublishedBySlugAsync("middle")).ReturnsAsync(post);
        _posts.Setup(p => p.GetPublishedNeighboursAsync(post))
            .ReturnsAsync((new PostNavLinkDto("Older", "older"), new PostNavLinkDto("Newer", "newer")));

        var result = await _sut.GetPublishedPostBySlugAsync("middle");

        result!.Post.Slug.Should().Be("middle");
        result.Older!.Slug.Should().Be("older");
        result.Newer!.Slug.Should().Be("newer");
    }

    [Fact]
    public async Task GetPublishedPostBySlugAsync_returns_null_when_missing_or_draft()
    {
        _posts.Setup(p => p.GetPublishedBySlugAsync("draft")).ReturnsAsync((Post?)null);

        (await _sut.GetPublishedPostBySlugAsync("draft")).Should().BeNull();
        _posts.Verify(p => p.GetPublishedNeighboursAsync(It.IsAny<Post>()), Times.Never);
    }

    [Fact]
    public async Task GetPostForEditAsync_maps_editable_fields()
    {
        var post = Published(4, "edit-me", Now.UtcDateTime);
        post.DisplayInFull = true;
        post.PostTags.Add(new PostTag { TagId = 9, Tag = new Tag { Id = 9, Name = "x", Slug = "x" } });
        _posts.Setup(p => p.GetByIdAsync(4)).ReturnsAsync(post);

        var (dto, frozenSlug) = (await _sut.GetPostForEditAsync(4))!;

        dto.Id.Should().Be(4);
        dto.Title.Should().Be(post.Title);
        dto.Content.Should().Be(post.Content);
        dto.DisplayInFull.Should().BeTrue();
        dto.IsPublished.Should().BeTrue();
        dto.TagIds.Should().Equal(9);
        frozenSlug.Should().Be("edit-me");
    }

    [Fact]
    public async Task GetPostForEditAsync_leaves_FrozenSlug_null_for_a_never_published_draft()
    {
        _posts.Setup(p => p.GetByIdAsync(7)).ReturnsAsync(Draft(7, "Still drafting"));

        (await _sut.GetPostForEditAsync(7))!.FrozenSlug.Should().BeNull();
    }

    [Fact]
    public async Task GetPostForEditAsync_returns_null_when_missing()
    {
        (await _sut.GetPostForEditAsync(404)).Should().BeNull();
    }

    #endregion

    #region Slug preview

    [Theory]
    [InlineData(false, false, "my-post")]
    [InlineData(true, false, "my-post-2")]
    [InlineData(true, true, "my-post-3")]
    public async Task GetSlugPreviewAsync_returns_the_slug_saving_would_give(bool baseTaken, bool secondTaken, string expected)
    {
        _posts.Setup(p => p.SlugExistsAsync("my-post", 5)).ReturnsAsync(baseTaken);
        _posts.Setup(p => p.SlugExistsAsync("my-post-2", 5)).ReturnsAsync(secondTaken);

        (await _sut.GetSlugPreviewAsync("My post", 5)).Should().Be(expected);
    }

    [Fact]
    public async Task GetSlugPreviewAsync_is_empty_for_a_title_with_nothing_usable()
    {
        (await _sut.GetSlugPreviewAsync("!!!", null)).Should().BeEmpty();
        _posts.Verify(p => p.SlugExistsAsync(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
    }

    #endregion

    #region Create

    [Fact]
    public async Task CreatePostAsync_creates_draft_with_slug_from_title_and_clock_time()
    {
        var result = await _sut.CreatePostAsync(new CreatePostDto { Title = " My First Post! ", Content = "Body" });

        result.Succeeded.Should().BeTrue();
        result.Value!.Title.Should().Be("My First Post!");
        result.Value.Slug.Should().Be("my-first-post");
        result.Value.IsPublished.Should().BeFalse();
        result.Value.PublishedAt.Should().BeNull();
        _posts.Verify(p => p.AddAsync(It.Is<Post>(x => x.CreatedAt == Now.UtcDateTime), It.IsAny<IReadOnlyCollection<int>>()), Times.Once);
    }

    [Fact]
    public async Task CreatePostAsync_publishes_when_requested()
    {
        var result = await _sut.CreatePostAsync(new CreatePostDto { Title = "Live", Content = "Body", IsPublished = true });

        result.Value!.IsPublished.Should().BeTrue();
        result.Value.PublishedAt.Should().Be(Now.UtcDateTime);
        result.Value.IsSlugFrozen.Should().BeTrue();
    }

    [Fact]
    public async Task CreatePostAsync_passes_distinct_tag_ids_to_a_single_save()
    {
        await _sut.CreatePostAsync(new CreatePostDto { Title = "T", Content = "C", TagIds = new() { 3, 3, 7 } });

        _posts.Verify(p => p.AddAsync(It.IsAny<Post>(),
            It.Is<IReadOnlyCollection<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 3, 7 }))), Times.Once);
        _posts.Verify(p => p.GetByIdAsync(It.IsAny<int>()), Times.Never, "the saved post is returned without a read-back");
    }

    [Fact]
    public async Task CreatePostAsync_adds_numeric_suffix_when_slug_is_taken()
    {
        _posts.Setup(p => p.SlugExistsAsync("hello", null)).ReturnsAsync(true);
        _posts.Setup(p => p.SlugExistsAsync("hello-2", null)).ReturnsAsync(true);

        var result = await _sut.CreatePostAsync(new CreatePostDto { Title = "Hello", Content = "Body" });

        result.Value!.Slug.Should().Be("hello-3");
    }

    [Fact]
    public async Task CreatePostAsync_retries_with_a_new_slug_when_a_concurrent_save_took_it()
    {
        var attempts = 0;
        _posts.Setup(p => p.AddAsync(It.IsAny<Post>(), It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync((Post p, IReadOnlyCollection<int> _) =>
            {
                if (attempts++ == 0)
                {
                    // Simulate another request inserting "hello" between check and insert.
                    _posts.Setup(r => r.SlugExistsAsync("hello", null)).ReturnsAsync(true);
                    throw new DuplicateSlugException("hello");
                }
                return p;
            });

        var result = await _sut.CreatePostAsync(new CreatePostDto { Title = "Hello", Content = "Body" });

        result.Value!.Slug.Should().Be("hello-2");
        attempts.Should().Be(2);
    }

    [Fact]
    public async Task CreatePostAsync_returns_a_title_error_if_slug_keeps_clashing()
    {
        _posts.Setup(p => p.AddAsync(It.IsAny<Post>(), It.IsAny<IReadOnlyCollection<int>>()))
            .ThrowsAsync(new DuplicateSlugException("hello"));

        var result = await _sut.CreatePostAsync(new CreatePostDto { Title = "Hello", Content = "Body" });

        result.Errors.Should().ContainKey("Title");
    }

    [Fact]
    public async Task CreatePostAsync_returns_errors_and_saves_nothing_when_invalid()
    {
        var result = await _sut.CreatePostAsync(new CreatePostDto { Title = "!!!", Content = "" });

        result.Succeeded.Should().BeFalse();
        result.Errors.Keys.Should().Contain(new[] { "Title", "Content" });
        _posts.Verify(p => p.AddAsync(It.IsAny<Post>(), It.IsAny<IReadOnlyCollection<int>>()), Times.Never);
    }

    [Fact]
    public async Task CreatePostAsync_rejects_unknown_tag_ids()
    {
        _tags.Setup(t => t.CountExistingAsync(It.IsAny<IReadOnlyCollection<int>>())).ReturnsAsync(0);

        var result = await _sut.CreatePostAsync(new CreatePostDto { Title = "T", Content = "C", TagIds = new() { 99 } });

        result.Errors.Should().ContainKey("TagIds");
        _posts.Verify(p => p.AddAsync(It.IsAny<Post>(), It.IsAny<IReadOnlyCollection<int>>()), Times.Never);
    }

    #endregion

    #region Update

    [Fact]
    public async Task UpdatePostAsync_returns_not_found_for_missing_post()
    {
        var result = await _sut.UpdatePostAsync(new UpdatePostDto { Id = 404, Title = "T", Content = "C" });

        result.IsNotFound.Should().BeTrue();
        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task UpdatePostAsync_renaming_a_draft_changes_its_slug()
    {
        var draft = Draft(5, "Old title");
        _posts.Setup(p => p.GetByIdAsync(5)).ReturnsAsync(draft);

        var result = await _sut.UpdatePostAsync(new UpdatePostDto { Id = 5, Title = "New title", Content = "C" });

        result.Value!.Slug.Should().Be("new-title");
        result.Value.IsSlugFrozen.Should().BeFalse();
        _posts.Verify(p => p.SlugExistsAsync("new-title", 5), Times.Once);
    }

    [Fact]
    public async Task UpdatePostAsync_retries_renamed_draft_when_a_concurrent_save_took_the_slug()
    {
        _posts.Setup(p => p.GetByIdAsync(5)).ReturnsAsync(() => Draft(5, "Old title"));
        var attempts = 0;
        _posts.Setup(p => p.UpdateAsync(It.IsAny<Post>(), It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync((Post p, IReadOnlyCollection<int> _) =>
            {
                if (attempts++ == 0)
                {
                    _posts.Setup(r => r.SlugExistsAsync("new-title", 5)).ReturnsAsync(true);
                    throw new DuplicateSlugException("new-title");
                }
                return p;
            });

        var result = await _sut.UpdatePostAsync(new UpdatePostDto { Id = 5, Title = "New title", Content = "C" });

        result.Value!.Slug.Should().Be("new-title-2");
    }

    [Fact]
    public async Task UpdatePostAsync_renaming_a_published_post_keeps_its_slug()
    {
        var post = Published(6, "original-slug", Now.UtcDateTime.AddDays(-1));
        _posts.Setup(p => p.GetByIdAsync(6)).ReturnsAsync(post);

        var result = await _sut.UpdatePostAsync(new UpdatePostDto
        {
            Id = 6, Title = "Fixed typo in title", Content = "C", IsPublished = true
        });

        result.Value!.Title.Should().Be("Fixed typo in title");
        result.Value.Slug.Should().Be("original-slug");
        _posts.Verify(p => p.SlugExistsAsync(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePostAsync_publishing_a_draft_sets_PublishedAt()
    {
        _posts.Setup(p => p.GetByIdAsync(5)).ReturnsAsync(Draft(5, "Draft"));

        var result = await _sut.UpdatePostAsync(new UpdatePostDto { Id = 5, Title = "Draft", Content = "C", IsPublished = true });

        result.Value!.IsPublished.Should().BeTrue();
        result.Value.PublishedAt.Should().Be(Now.UtcDateTime);
    }

    [Fact]
    public async Task UpdatePostAsync_keeps_original_PublishedAt_for_already_published_post()
    {
        var publishedAt = Now.UtcDateTime.AddDays(-3);
        _posts.Setup(p => p.GetByIdAsync(6)).ReturnsAsync(Published(6, "p", publishedAt));

        var result = await _sut.UpdatePostAsync(new UpdatePostDto { Id = 6, Title = "P", Content = "C", IsPublished = true });

        result.Value!.PublishedAt.Should().Be(publishedAt);
        _posts.Verify(p => p.UpdateAsync(It.Is<Post>(x => x.UpdatedAt == Now.UtcDateTime), It.IsAny<IReadOnlyCollection<int>>()), Times.Once);
    }

    [Fact]
    public async Task UpdatePostAsync_can_unpublish()
    {
        _posts.Setup(p => p.GetByIdAsync(6)).ReturnsAsync(Published(6, "p", Now.UtcDateTime));

        var result = await _sut.UpdatePostAsync(new UpdatePostDto { Id = 6, Title = "P", Content = "C", IsPublished = false });

        result.Value!.IsPublished.Should().BeFalse();
        result.Value.Slug.Should().Be("p");
    }

    [Fact]
    public async Task UpdatePostAsync_saves_fields_and_tags_in_one_call()
    {
        _posts.Setup(p => p.GetByIdAsync(5)).ReturnsAsync(Draft(5, "Draft"));

        await _sut.UpdatePostAsync(new UpdatePostDto
        {
            Id = 5, Title = "Draft", Content = "New body", DisplayInFull = true, TagIds = new() { 2 }
        });

        _posts.Verify(p => p.UpdateAsync(
            It.Is<Post>(x => x.Content == "New body" && x.DisplayInFull),
            It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 2 }))), Times.Once);
    }

    [Fact]
    public async Task UpdatePostAsync_returns_errors_when_invalid()
    {
        var result = await _sut.UpdatePostAsync(new UpdatePostDto { Id = 5, Title = "", Content = "C" });

        result.Errors.Should().ContainKey("Title");
        _posts.Verify(p => p.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    #endregion

    [Fact]
    public async Task DeletePostAsync_delegates_to_repository()
    {
        _posts.Setup(p => p.DeleteAsync(3)).ReturnsAsync(true);

        (await _sut.DeletePostAsync(3)).Should().BeTrue();
        (await _sut.DeletePostAsync(4)).Should().BeFalse();
    }

    private static Post Published(int id, string slug, DateTime publishedAt, string content = "Content") => new()
    {
        Id = id,
        Title = slug,
        Slug = slug,
        Content = content,
        IsPublished = true,
        PublishedAt = publishedAt,
        CreatedAt = publishedAt,
        UpdatedAt = publishedAt
    };

    private static Post Draft(int id, string title) => new()
    {
        Id = id,
        Title = title,
        Slug = title.ToLowerInvariant().Replace(' ', '-'),
        Content = "Content",
        CreatedAt = Now.UtcDateTime.AddDays(-1),
        UpdatedAt = Now.UtcDateTime.AddDays(-1)
    };
}
