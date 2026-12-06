using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Domain.Rules;
using JoeBlogs.Domain.Entities;

namespace JoeBlogs.Application.Services;

public class TagService : ITagService
{
    private readonly ITagRepository _tagRepository;

    public TagService(ITagRepository tagRepository)
    {
        _tagRepository = tagRepository;
    }

    public async Task<IReadOnlyList<TagDto>> GetAllTagsAsync()
    {
        var tags = await _tagRepository.GetAllAsync();
        return tags.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<TagDto>> GetAllTagsWithCountsAsync()
    {
        var tagsWithCounts = await _tagRepository.GetAllWithPublishedPostCountAsync();
        return tagsWithCounts.Select(x => new TagDto
        {
            Id = x.Tag.Id,
            Name = x.Tag.Name,
            Slug = x.Tag.Slug,
            PostCount = x.PublishedPostCount
        }).ToList();
    }

    public async Task<TagDto?> GetTagByIdAsync(int id)
    {
        var tag = await _tagRepository.GetByIdAsync(id);
        return tag is null ? null : MapToDto(tag);
    }

    public async Task<TagDto?> GetTagBySlugAsync(string slug)
    {
        var tag = await _tagRepository.GetBySlugAsync(slug);
        return tag is null ? null : MapToDto(tag);
    }

    public async Task<TagDto> CreateTagAsync(CreateTagDto dto)
    {
        var existing = await _tagRepository.GetByNameAsync(dto.Name);
        if (existing is not null)
        {
            throw new InvalidOperationException($"A tag with name '{dto.Name}' already exists.");
        }

        var tag = new Tag
        {
            Name = dto.Name,
            Slug = Slug.GenerateSlug(dto.Name),
            CreatedAt = DateTime.UtcNow
        };

        var created = await _tagRepository.AddAsync(tag);
        return MapToDto(created);
    }

    public async Task<bool> DeleteTagAsync(int id)
    {
        var tag = await _tagRepository.GetByIdAsync(id);
        if (tag is null) return false;

        await _tagRepository.DeleteAsync(tag);
        return true;
    }

    private static TagDto MapToDto(Tag tag)
    {
        return new TagDto
        {
            Id = tag.Id,
            Name = tag.Name,
            Slug = tag.Slug
        };
    }
}
