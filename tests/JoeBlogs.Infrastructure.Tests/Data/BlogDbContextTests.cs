using FluentAssertions;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Tests.Data;

public class BlogDbContextTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly BlogDbContext _context;

    public BlogDbContextTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<BlogDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new BlogDbContext(options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public void DbContext_Should_Have_Posts_DbSet()
    {
        _context.Posts.Should().NotBeNull();
    }

    [Fact]
    public void DbContext_Should_Have_Tags_DbSet()
    {
        _context.Tags.Should().NotBeNull();
    }

    [Fact]
    public void DbContext_Should_Have_PostTags_DbSet()
    {
        _context.PostTags.Should().NotBeNull();
    }

    [Fact]
    public async Task Post_Should_Have_Required_Title()
    {
        var post = new Post
        {
            Title = null!,
            Slug = "test",
            Content = "content",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Posts.Add(post);
        var act = () => _context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Post_Should_Have_Required_Slug()
    {
        var post = new Post
        {
            Title = "Test",
            Slug = null!,
            Content = "content",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Posts.Add(post);
        var act = () => _context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Post_Slug_Should_Be_Unique()
    {
        var post1 = new Post
        {
            Title = "Test 1",
            Slug = "test",
            Content = "content",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var post2 = new Post
        {
            Title = "Test 2",
            Slug = "test",
            Content = "other content",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Posts.Add(post1);
        await _context.SaveChangesAsync();

        _context.Posts.Add(post2);
        var act = () => _context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Tag_Should_Have_Required_Name()
    {
        var tag = new Tag
        {
            Name = null!,
            Slug = "test",
            CreatedAt = DateTime.UtcNow
        };

        _context.Tags.Add(tag);
        var act = () => _context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Tag_Name_Should_Be_Unique()
    {
        var tag1 = new Tag { Name = "CSharp", Slug = "csharp", CreatedAt = DateTime.UtcNow };
        var tag2 = new Tag { Name = "CSharp", Slug = "csharp-2", CreatedAt = DateTime.UtcNow };

        _context.Tags.Add(tag1);
        await _context.SaveChangesAsync();

        _context.Tags.Add(tag2);
        var act = () => _context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Tag_Slug_Should_Be_Unique()
    {
        var tag1 = new Tag { Name = "CSharp", Slug = "csharp", CreatedAt = DateTime.UtcNow };
        var tag2 = new Tag { Name = "CSharp2", Slug = "csharp", CreatedAt = DateTime.UtcNow };

        _context.Tags.Add(tag1);
        await _context.SaveChangesAsync();

        _context.Tags.Add(tag2);
        var act = () => _context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task PostTag_Should_Have_Composite_Primary_Key()
    {
        var post = new Post
        {
            Title = "Test",
            Slug = "test",
            Content = "content",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var tag = new Tag { Name = "CSharp", Slug = "csharp", CreatedAt = DateTime.UtcNow };

        _context.Posts.Add(post);
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        var postTag1 = new PostTag { PostId = post.Id, TagId = tag.Id };
        _context.PostTags.Add(postTag1);
        await _context.SaveChangesAsync();

        // Adding duplicate should fail
        _context.ChangeTracker.Clear();
        var postTag2 = new PostTag { PostId = post.Id, TagId = tag.Id };
        _context.PostTags.Add(postTag2);
        var act = () => _context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Post_Should_Navigate_To_Tags_Through_PostTags()
    {
        var post = new Post
        {
            Title = "Test",
            Slug = "test",
            Content = "content",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var tag = new Tag { Name = "CSharp", Slug = "csharp", CreatedAt = DateTime.UtcNow };

        post.PostTags.Add(new PostTag { Post = post, Tag = tag });
        _context.Posts.Add(post);
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

        var savedPost = await _context.Posts
            .Include(p => p.PostTags)
            .ThenInclude(pt => pt.Tag)
            .FirstAsync(p => p.Id == post.Id);

        savedPost.PostTags.Should().HaveCount(1);
        savedPost.PostTags.First().Tag.Name.Should().Be("CSharp");
    }

    [Fact]
    public async Task Deleting_Post_Should_Cascade_Delete_PostTags()
    {
        var post = new Post
        {
            Title = "Test",
            Slug = "test",
            Content = "content",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var tag = new Tag { Name = "CSharp", Slug = "csharp", CreatedAt = DateTime.UtcNow };

        post.PostTags.Add(new PostTag { Post = post, Tag = tag });
        _context.Posts.Add(post);
        await _context.SaveChangesAsync();

        _context.Posts.Remove(post);
        await _context.SaveChangesAsync();

        var postTags = await _context.PostTags.ToListAsync();
        postTags.Should().BeEmpty();
    }

    [Fact]
    public async Task Post_DisplayInFull_Should_RoundTrip()
    {
        var post = new Post
        {
            Title = "Override",
            Slug = "override",
            Content = "content",
            DisplayInFull = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Posts.Add(post);
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

        var fetched = await _context.Posts.FirstAsync(p => p.Slug == "override");
        fetched.DisplayInFull.Should().BeTrue();
    }

    [Fact]
    public async Task Post_DisplayInFull_Should_DefaultToFalse()
    {
        var post = new Post
        {
            Title = "Default",
            Slug = "default",
            Content = "content",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Posts.Add(post);
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

        var fetched = await _context.Posts.FirstAsync(p => p.Slug == "default");
        fetched.DisplayInFull.Should().BeFalse();
    }

    [Fact]
    public async Task Post_Title_Should_Have_MaxLength_200()
    {
        var entityType = _context.Model.FindEntityType(typeof(Post))!;
        var titleProperty = entityType.FindProperty(nameof(Post.Title))!;

        titleProperty.GetMaxLength().Should().Be(200);
    }

    [Fact]
    public async Task Tag_Name_Should_Have_MaxLength_50()
    {
        var entityType = _context.Model.FindEntityType(typeof(Tag))!;
        var nameProperty = entityType.FindProperty(nameof(Tag.Name))!;

        nameProperty.GetMaxLength().Should().Be(50);
    }
}
