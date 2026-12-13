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

public class TagServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<ITagRepository> _tags = new();
    private readonly TagService _sut;

    public TagServiceTests()
    {
        _sut = new TagService(_tags.Object, new CreateTagDtoValidator(_tags.Object), new FakeTimeProvider(Now));
        _tags.Setup(t => t.AddAsync(It.IsAny<Tag>())).ReturnsAsync((Tag t) => { t.Id = 1; return t; });
    }

    [Fact]
    public async Task GetAllTagsAsync_maps_tags()
    {
        _tags.Setup(t => t.GetAllAsync()).ReturnsAsync(new[] { new Tag { Id = 1, Name = "C#", Slug = "csharp" } });

        var result = await _sut.GetAllTagsAsync();

        result.Should().ContainSingle(t => t.Id == 1 && t.Name == "C#" && t.Slug == "csharp");
    }

    [Fact]
    public async Task GetAllTagsWithCountsAsync_maps_counts()
    {
        _tags.Setup(t => t.GetAllWithPublishedPostCountAsync())
            .ReturnsAsync(new[] { (new Tag { Id = 1, Name = "a", Slug = "a" }, 3) });

        (await _sut.GetAllTagsWithCountsAsync()).Single().PostCount.Should().Be(3);
    }

    [Fact]
    public async Task GetTagBySlugAsync_maps_the_tag()
    {
        _tags.Setup(t => t.GetBySlugAsync("csharp")).ReturnsAsync(new Tag { Id = 1, Name = "C#", Slug = "csharp" });

        var result = await _sut.GetTagBySlugAsync("csharp");

        result.Should().BeEquivalentTo(new TagDto { Id = 1, Name = "C#", Slug = "csharp" });
    }

    [Fact]
    public async Task GetTagBySlugAsync_returns_null_for_an_unknown_slug()
    {
        (await _sut.GetTagBySlugAsync("nope")).Should().BeNull();
    }

    [Fact]
    public async Task CreateTagAsync_trims_name_generates_slug_and_uses_clock()
    {
        var result = await _sut.CreateTagAsync(new CreateTagDto { Name = "  Entity Framework  " });

        result.Succeeded.Should().BeTrue();
        result.Value!.Name.Should().Be("Entity Framework");
        result.Value.Slug.Should().Be("entity-framework");
        _tags.Verify(t => t.AddAsync(It.Is<Tag>(x => x.CreatedAt == Now.UtcDateTime)), Times.Once);
    }

    [Fact]
    public async Task CreateTagAsync_returns_friendly_error_when_slug_is_taken()
    {
        _tags.Setup(t => t.SlugExistsAsync("csharp")).ReturnsAsync(true);

        var result = await _sut.CreateTagAsync(new CreateTagDto { Name = "c#" });

        result.Succeeded.Should().BeFalse();
        result.Errors["Name"].Should().ContainSingle("A tag with this name already exists.");
        _tags.Verify(t => t.AddAsync(It.IsAny<Tag>()), Times.Never);
    }

    [Fact]
    public async Task CreateTagAsync_returns_friendly_error_when_a_concurrent_save_took_the_slug()
    {
        _tags.Setup(t => t.AddAsync(It.IsAny<Tag>())).ThrowsAsync(new DuplicateSlugException("blazor"));

        var result = await _sut.CreateTagAsync(new CreateTagDto { Name = "Blazor" });

        result.Errors["Name"].Should().ContainSingle("A tag with this name already exists.");
    }

    [Fact]
    public async Task CreateTagAsync_rejects_name_without_letters_or_numbers()
    {
        var result = await _sut.CreateTagAsync(new CreateTagDto { Name = "!!!" });

        result.Errors.Should().ContainKey("Name");
        _tags.Verify(t => t.AddAsync(It.IsAny<Tag>()), Times.Never);
    }

    [Fact]
    public async Task DeleteTagAsync_delegates_to_repository()
    {
        _tags.Setup(t => t.DeleteAsync(2)).ReturnsAsync(true);

        (await _sut.DeleteTagAsync(2)).Should().BeTrue();
        (await _sut.DeleteTagAsync(3)).Should().BeFalse();
    }
}
