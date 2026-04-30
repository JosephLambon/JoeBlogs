using FluentAssertions;
using JoeBlogs.Core.DTOs;
using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Models;
using JoeBlogs.Core.Services;
using Moq;

namespace JoeBlogs.Core.Tests.Services;

public class PostServiceTests
{
    private readonly Mock<IPostRepository> _postRepoMock;
    private readonly Mock<ITagRepository> _tagRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly PostService _sut;

    public PostServiceTests()
    {
        _postRepoMock = new Mock<IPostRepository>();
        _tagRepoMock = new Mock<ITagRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _sut = new PostService(_postRepoMock.Object, _tagRepoMock.Object, _unitOfWorkMock.Object);
    }

    #region GetPublishedPostsAsync

    [Fact]
    public async Task GetPublishedPostsAsync_ReturnsOnlyPublishedPosts()
    {
        var posts = new List<Post>
        {
            CreatePost(1, "First Post", isPublished: true),
            CreatePost(2, "Second Post", isPublished: true)
        };
        _postRepoMock.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync(posts);

        var result = await _sut.GetPublishedPostsAsync();

        result.Should().HaveCount(2);
        result.Should().AllSatisfy(p => p.IsPublished.Should().BeTrue());
    }

    [Fact]
    public async Task GetPublishedPostsAsync_ReturnsEmpty_WhenNoPosts()
    {
        _postRepoMock.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync(new List<Post>());

        var result = await _sut.GetPublishedPostsAsync();

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetPublishedPostsAsync_MapsTagsCorrectly()
    {
        var tag = new Tag { Id = 1, Name = "C#", Slug = "c" };
        var post = CreatePost(1, "Post With Tags", isPublished: true);
        post.PostTags.Add(new PostTag { PostId = 1, Post = post, TagId = 1, Tag = tag });
        _postRepoMock.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync(new List<Post> { post });

        var result = await _sut.GetPublishedPostsAsync();

        result.First().Tags.Should().ContainSingle(t => t.Name == "C#" && t.Slug == "c");
    }

    [Fact]
    public async Task GetPublishedPostsAsync_PostType_IsLong_WhenContentExceeds2000Chars()
    {
        var post = CreatePost(1, "Long Post", isPublished: true);
        post.Content = new string('a', 2500);
        _postRepoMock.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync(new List<Post> { post });

        var result = await _sut.GetPublishedPostsAsync();

        result.First().PostType.Should().Be(PostType.Long);
    }

    [Fact]
    public async Task GetPublishedPostsAsync_PostType_IsShort_WhenContentAtOrUnder2000Chars()
    {
        var post = CreatePost(1, "Short Post", isPublished: true);
        post.Content = new string('a', 2000);
        _postRepoMock.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync(new List<Post> { post });

        var result = await _sut.GetPublishedPostsAsync();

        result.First().PostType.Should().Be(PostType.Short);
    }

    [Fact]
    public async Task GetPublishedPostsAsync_DisplayContent_IsTruncated_ForLongContent()
    {
        var post = CreatePost(1, "Long Post", isPublished: true);
        post.Content = new string('a', 2500);
        _postRepoMock.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync(new List<Post> { post });

        var result = await _sut.GetPublishedPostsAsync();

        var summary = result.First();
        summary.IsTruncated.Should().BeTrue();
        summary.DisplayContent.Should().EndWith(" …");
    }

    [Fact]
    public async Task GetPublishedPostsAsync_DisplayContent_IsFull_WhenDisplayInFullIsTrue()
    {
        var post = CreatePost(1, "Long Post", isPublished: true);
        post.Content = new string('a', 5000);
        post.DisplayInFull = true;
        _postRepoMock.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync(new List<Post> { post });

        var result = await _sut.GetPublishedPostsAsync();

        var summary = result.First();
        summary.IsTruncated.Should().BeFalse();
        summary.DisplayContent.Should().Be(post.Content);
        summary.DisplayInFull.Should().BeTrue();
    }

    [Fact]
    public async Task GetPublishedPostsAsync_DisplayContent_IsFull_ForShortContent()
    {
        var post = CreatePost(1, "Short Post", isPublished: true);
        post.Content = "A short body.";
        _postRepoMock.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync(new List<Post> { post });

        var result = await _sut.GetPublishedPostsAsync();

        var summary = result.First();
        summary.IsTruncated.Should().BeFalse();
        summary.DisplayContent.Should().Be("A short body.");
    }

    #endregion

    #region GetPublishedPostsByTagAsync

    [Fact]
    public async Task GetPublishedPostsByTagAsync_ReturnsFilteredPosts()
    {
        var posts = new List<Post> { CreatePost(1, "Tagged Post", isPublished: true) };
        _postRepoMock.Setup(r => r.GetPublishedByTagAsync("c")).ReturnsAsync(posts);

        var result = await _sut.GetPublishedPostsByTagAsync("c");

        result.Should().ContainSingle();
    }

    #endregion

    #region GetPostBySlugAsync

    [Fact]
    public async Task GetPostBySlugAsync_ReturnsPost_WhenFound()
    {
        var post = CreatePost(1, "My Post");
        _postRepoMock.Setup(r => r.GetBySlugAsync("my-post")).ReturnsAsync(post);

        var result = await _sut.GetPostBySlugAsync("my-post");

        result.Should().NotBeNull();
        result!.Title.Should().Be("My Post");
        result.Slug.Should().Be("my-post");
    }

    [Fact]
    public async Task GetPostBySlugAsync_ReturnsNull_WhenNotFound()
    {
        _postRepoMock.Setup(r => r.GetBySlugAsync("nonexistent")).ReturnsAsync((Post?)null);

        var result = await _sut.GetPostBySlugAsync("nonexistent");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetPostBySlugAsync_DtoIncludesDisplayInFull()
    {
        var post = CreatePost(1, "My Post");
        post.DisplayInFull = true;
        _postRepoMock.Setup(r => r.GetBySlugAsync("my-post")).ReturnsAsync(post);

        var result = await _sut.GetPostBySlugAsync("my-post");

        result!.DisplayInFull.Should().BeTrue();
    }

    #endregion

    #region GetPostByIdAsync

    [Fact]
    public async Task GetPostByIdAsync_ReturnsPost_WhenFound()
    {
        var post = CreatePost(1, "My Post");
        _postRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(post);

        var result = await _sut.GetPostByIdAsync(1);

        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
    }

    [Fact]
    public async Task GetPostByIdAsync_ReturnsNull_WhenNotFound()
    {
        _postRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Post?)null);

        var result = await _sut.GetPostByIdAsync(999);

        result.Should().BeNull();
    }

    #endregion

    #region GetAllPostsAsync

    [Fact]
    public async Task GetAllPostsAsync_ReturnsAllPosts()
    {
        var posts = new List<Post>
        {
            CreatePost(1, "Published", isPublished: true),
            CreatePost(2, "Draft", isPublished: false)
        };
        _postRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(posts);

        var result = await _sut.GetAllPostsAsync();

        result.Should().HaveCount(2);
    }

    #endregion

    #region CreatePostAsync

    [Fact]
    public async Task CreatePostAsync_CreatesPost_WithCorrectSlug()
    {
        var dto = new CreatePostDto
        {
            Title = "My First Blog Post!",
            Content = "# Hello World",
            IsPublished = false,
            TagIds = new List<int>()
        };

        Post? captured = null;
        _postRepoMock.Setup(r => r.AddAsync(It.IsAny<Post>()))
            .ReturnsAsync((Post p) => { p.Id = 1; captured = p; return p; });
        _postRepoMock.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(() => captured);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.CreatePostAsync(dto);

        result.Title.Should().Be("My First Blog Post!");
        result.Slug.Should().Be("my-first-blog-post");
        result.IsPublished.Should().BeFalse();
        result.PublishedAt.Should().BeNull();
    }

    [Fact]
    public async Task CreatePostAsync_SetsPublishedAt_WhenPublished()
    {
        var dto = new CreatePostDto
        {
            Title = "Published Post",
            Content = "Content",
            IsPublished = true,
            TagIds = new List<int>()
        };

        Post? captured = null;
        _postRepoMock.Setup(r => r.AddAsync(It.IsAny<Post>()))
            .ReturnsAsync((Post p) => { p.Id = 1; captured = p; return p; });
        _postRepoMock.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(() => captured);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.CreatePostAsync(dto);

        result.IsPublished.Should().BeTrue();
        result.PublishedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task CreatePostAsync_PersistsDisplayInFull()
    {
        var dto = new CreatePostDto
        {
            Title = "Override",
            Content = "Content",
            DisplayInFull = true,
            IsPublished = false,
            TagIds = new List<int>()
        };

        Post? captured = null;
        _postRepoMock.Setup(r => r.AddAsync(It.IsAny<Post>()))
            .ReturnsAsync((Post p) => { p.Id = 1; captured = p; return p; });
        _postRepoMock.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(() => captured);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.CreatePostAsync(dto);

        captured!.DisplayInFull.Should().BeTrue();
        result.DisplayInFull.Should().BeTrue();
    }

    [Fact]
    public async Task CreatePostAsync_AssociatesTags()
    {
        var tag = new Tag { Id = 1, Name = "C#", Slug = "c" };
        var dto = new CreatePostDto
        {
            Title = "Tagged Post",
            Content = "Content",
            IsPublished = false,
            TagIds = new List<int> { 1 }
        };

        _tagRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(tag);
        _postRepoMock.Setup(r => r.AddAsync(It.IsAny<Post>()))
            .ReturnsAsync((Post p) => { p.Id = 1; return p; });
        _postRepoMock.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(() =>
            {
                var p = CreatePost(1, "Tagged Post");
                p.PostTags.Add(new PostTag { PostId = 1, TagId = 1, Tag = tag });
                return p;
            });
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.CreatePostAsync(dto);

        result.Tags.Should().ContainSingle(t => t.Name == "C#");
    }

    [Fact]
    public async Task CreatePostAsync_IgnoresInvalidTagIds()
    {
        var dto = new CreatePostDto
        {
            Title = "Post",
            Content = "Content",
            IsPublished = false,
            TagIds = new List<int> { 999 }
        };

        _tagRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Tag?)null);
        Post? captured = null;
        _postRepoMock.Setup(r => r.AddAsync(It.IsAny<Post>()))
            .ReturnsAsync((Post p) => { p.Id = 1; captured = p; return p; });
        _postRepoMock.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(() => captured);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.CreatePostAsync(dto);

        result.Tags.Should().BeEmpty();
    }

    [Fact]
    public async Task CreatePostAsync_CallsSaveChanges()
    {
        var dto = new CreatePostDto
        {
            Title = "Post",
            Content = "Content",
            IsPublished = false,
            TagIds = new List<int>()
        };

        Post? captured = null;
        _postRepoMock.Setup(r => r.AddAsync(It.IsAny<Post>()))
            .ReturnsAsync((Post p) => { p.Id = 1; captured = p; return p; });
        _postRepoMock.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(() => captured);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        await _sut.CreatePostAsync(dto);

        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region UpdatePostAsync

    [Fact]
    public async Task UpdatePostAsync_UpdatesPost_WhenFound()
    {
        var existingPost = CreatePost(1, "Old Title");
        var dto = new UpdatePostDto
        {
            Id = 1,
            Title = "New Title",
            Content = "Updated content",
            IsPublished = false,
            TagIds = new List<int>()
        };

        _postRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existingPost);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.UpdatePostAsync(dto);

        result.Should().NotBeNull();
        result!.Title.Should().Be("New Title");
        result.Slug.Should().Be("new-title");
    }

    [Fact]
    public async Task UpdatePostAsync_ReturnsNull_WhenNotFound()
    {
        var dto = new UpdatePostDto { Id = 999, Title = "Title", Content = "Content" };
        _postRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Post?)null);

        var result = await _sut.UpdatePostAsync(dto);

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdatePostAsync_SetsPublishedAt_WhenNewlyPublished()
    {
        var existingPost = CreatePost(1, "Draft Post", isPublished: false);
        var dto = new UpdatePostDto
        {
            Id = 1,
            Title = "Draft Post",
            Content = "Content",
            IsPublished = true,
            TagIds = new List<int>()
        };

        _postRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existingPost);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.UpdatePostAsync(dto);

        result!.PublishedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdatePostAsync_PersistsDisplayInFull()
    {
        var existingPost = CreatePost(1, "Post");
        existingPost.DisplayInFull = false;
        var dto = new UpdatePostDto
        {
            Id = 1,
            Title = "Post",
            Content = "Content",
            DisplayInFull = true,
            IsPublished = false,
            TagIds = new List<int>()
        };

        _postRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existingPost);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.UpdatePostAsync(dto);

        existingPost.DisplayInFull.Should().BeTrue();
        result!.DisplayInFull.Should().BeTrue();
    }

    [Fact]
    public async Task UpdatePostAsync_UpdatesTags()
    {
        var tag = new Tag { Id = 2, Name = "Blazor", Slug = "blazor" };
        var existingPost = CreatePost(1, "Post");
        var dto = new UpdatePostDto
        {
            Id = 1,
            Title = "Post",
            Content = "Content",
            IsPublished = false,
            TagIds = new List<int> { 2 }
        };

        // First call: get existing post for update; second call: re-fetch with Tag navigation
        _postRepoMock.SetupSequence(r => r.GetByIdAsync(1))
            .ReturnsAsync(existingPost)
            .ReturnsAsync(() =>
            {
                var p = CreatePost(1, "Post");
                p.PostTags.Add(new PostTag { PostId = 1, TagId = 2, Tag = tag });
                return p;
            });
        _tagRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(tag);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.UpdatePostAsync(dto);

        result!.Tags.Should().ContainSingle(t => t.Name == "Blazor");
    }

    #endregion

    #region DeletePostAsync

    [Fact]
    public async Task DeletePostAsync_ReturnsTrue_WhenFound()
    {
        var post = CreatePost(1, "To Delete");
        _postRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(post);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.DeletePostAsync(1);

        result.Should().BeTrue();
        _postRepoMock.Verify(r => r.DeleteAsync(post), Times.Once);
    }

    [Fact]
    public async Task DeletePostAsync_ReturnsFalse_WhenNotFound()
    {
        _postRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Post?)null);

        var result = await _sut.DeletePostAsync(999);

        result.Should().BeFalse();
    }

    #endregion

    #region GenerateSlug

    [Theory]
    [InlineData("Hello World", "hello-world")]
    [InlineData("My First Blog Post!", "my-first-blog-post")]
    [InlineData("C# Tips & Tricks", "c-tips-tricks")]
    [InlineData("  Leading Spaces  ", "leading-spaces")]
    [InlineData("Multiple   Spaces", "multiple-spaces")]
    [InlineData("Special---Chars", "special-chars")]
    public void GenerateSlug_ProducesExpectedSlug(string input, string expected)
    {
        var result = Slug.GenerateSlug(input);

        result.Should().Be(expected);
    }

    #endregion

    private static Post CreatePost(int id, string title, bool isPublished = false)
    {
        return new Post
        {
            Id = id,
            Title = title,
            Slug = Slug.GenerateSlug(title),
            Content = $"Content for {title}",
            IsPublished = isPublished,
            PublishedAt = isPublished ? DateTime.UtcNow : null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            PostTags = new List<PostTag>()
        };
    }
}
