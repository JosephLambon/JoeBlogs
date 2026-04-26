using JoeBlogs.Core.DTOs;
using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Models;

namespace JoeBlogs.Core.Services;

public class TagService
{
    private readonly ITagRepository _tagRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TagService(ITagRepository tagRepository, IUnitOfWork unitOfWork)
    {
        _tagRepository = tagRepository;
        _unitOfWork = unitOfWork;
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
        await _unitOfWork.SaveChangesAsync();
        return MapToDto(created);
    }

    public async Task<bool> DeleteTagAsync(int id)
    {
        var tag = await _tagRepository.GetByIdAsync(id);
        if (tag is null) return false;

        await _tagRepository.DeleteAsync(tag);
        await _unitOfWork.SaveChangesAsync();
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
