using FluentAssertions;
using JoeBlogs.Core.DTOs;
using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Models;
using JoeBlogs.Core.Services;
using Moq;

namespace JoeBlogs.Core.Tests.Services;

public class TagServiceTests
{
    private readonly Mock<ITagRepository> _tagRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly TagService _sut;

    public TagServiceTests()
    {
        _tagRepoMock = new Mock<ITagRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _sut = new TagService(_tagRepoMock.Object, _unitOfWorkMock.Object);
    }

    #region GetAllTagsAsync

    [Fact]
    public async Task GetAllTagsAsync_ReturnsAllTags()
    {
        var tags = new List<Tag>
        {
            new Tag { Id = 1, Name = "C#", Slug = "csharp", CreatedAt = DateTime.UtcNow },
            new Tag { Id = 2, Name = "Blazor", Slug = "blazor", CreatedAt = DateTime.UtcNow }
        };
        _tagRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(tags);

        var result = await _sut.GetAllTagsAsync();

        result.Should().HaveCount(2);
        result.Select(t => t.Name).Should().Contain(new[] { "C#", "Blazor" });
    }

    [Fact]
    public async Task GetAllTagsAsync_ReturnsEmpty_WhenNoTags()
    {
        _tagRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Tag>());

        var result = await _sut.GetAllTagsAsync();

        result.Should().BeEmpty();
    }

    #endregion

    #region GetTagByIdAsync

    [Fact]
    public async Task GetTagByIdAsync_ReturnsTag_WhenFound()
    {
        var tag = new Tag { Id = 1, Name = "C#", Slug = "csharp", CreatedAt = DateTime.UtcNow };
        _tagRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(tag);

        var result = await _sut.GetTagByIdAsync(1);

        result.Should().NotBeNull();
        result!.Name.Should().Be("C#");
    }

    [Fact]
    public async Task GetTagByIdAsync_ReturnsNull_WhenNotFound()
    {
        _tagRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Tag?)null);

        var result = await _sut.GetTagByIdAsync(999);

        result.Should().BeNull();
    }

    #endregion

    #region GetTagBySlugAsync

    [Fact]
    public async Task GetTagBySlugAsync_ReturnsTag_WhenFound()
    {
        var tag = new Tag { Id = 1, Name = "C#", Slug = "csharp", CreatedAt = DateTime.UtcNow };
        _tagRepoMock.Setup(r => r.GetBySlugAsync("csharp")).ReturnsAsync(tag);

        var result = await _sut.GetTagBySlugAsync("csharp");

        result.Should().NotBeNull();
        result!.Slug.Should().Be("csharp");
    }

    [Fact]
    public async Task GetTagBySlugAsync_ReturnsNull_WhenNotFound()
    {
        _tagRepoMock.Setup(r => r.GetBySlugAsync("nonexistent")).ReturnsAsync((Tag?)null);

        var result = await _sut.GetTagBySlugAsync("nonexistent");

        result.Should().BeNull();
    }

    #endregion

    #region CreateTagAsync

    [Fact]
    public async Task CreateTagAsync_CreatesTag_WithCorrectSlug()
    {
        var dto = new CreateTagDto { Name = "Entity Framework" };

        _tagRepoMock.Setup(r => r.GetByNameAsync("Entity Framework")).ReturnsAsync((Tag?)null);
        _tagRepoMock.Setup(r => r.AddAsync(It.IsAny<Tag>()))
            .ReturnsAsync((Tag t) => { t.Id = 1; return t; });
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.CreateTagAsync(dto);

        result.Name.Should().Be("Entity Framework");
        result.Slug.Should().Be("entity-framework");
    }

    [Fact]
    public async Task CreateTagAsync_ThrowsException_WhenDuplicateName()
    {
        var dto = new CreateTagDto { Name = "C#" };
        var existing = new Tag { Id = 1, Name = "C#", Slug = "csharp" };
        _tagRepoMock.Setup(r => r.GetByNameAsync("C#")).ReturnsAsync(existing);

        var act = async () => await _sut.CreateTagAsync(dto);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task CreateTagAsync_CallsSaveChanges()
    {
        var dto = new CreateTagDto { Name = "NewTag" };

        _tagRepoMock.Setup(r => r.GetByNameAsync("NewTag")).ReturnsAsync((Tag?)null);
        _tagRepoMock.Setup(r => r.AddAsync(It.IsAny<Tag>()))
            .ReturnsAsync((Tag t) => { t.Id = 1; return t; });
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        await _sut.CreateTagAsync(dto);

        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region DeleteTagAsync

    [Fact]
    public async Task DeleteTagAsync_ReturnsTrue_WhenFound()
    {
        var tag = new Tag { Id = 1, Name = "C#", Slug = "csharp" };
        _tagRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(tag);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _sut.DeleteTagAsync(1);

        result.Should().BeTrue();
        _tagRepoMock.Verify(r => r.DeleteAsync(tag), Times.Once);
    }

    [Fact]
    public async Task DeleteTagAsync_ReturnsFalse_WhenNotFound()
    {
        _tagRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Tag?)null);

        var result = await _sut.DeleteTagAsync(999);

        result.Should().BeFalse();
    }

    #endregion

    #region GenerateSlug

    [Theory]
    [InlineData("C#", "c")]
    [InlineData("Entity Framework", "entity-framework")]
    [InlineData(".NET Core", "net-core")]
    [InlineData("ASP.NET", "aspnet")]
    [InlineData("  Spaces  ", "spaces")]
    public void GenerateSlug_ProducesExpectedSlug(string input, string expected)
    {
        var result = TagService.GenerateSlug(input);

        result.Should().Be(expected);
    }

    #endregion
}
