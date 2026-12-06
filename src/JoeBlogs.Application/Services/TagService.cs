using FluentValidation;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Exceptions;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Domain.Rules;

namespace JoeBlogs.Application.Services;

public class TagService : ITagService
{
    private const string DuplicateTagMessage = "A tag with this name already exists.";

    private readonly ITagRepository _tagRepository;
    private readonly IValidator<CreateTagDto> _createValidator;
    private readonly TimeProvider _clock;

    public TagService(ITagRepository tagRepository, IValidator<CreateTagDto> createValidator, TimeProvider clock)
    {
        _tagRepository = tagRepository;
        _createValidator = createValidator;
        _clock = clock;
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

    public async Task<ServiceResult<TagDto>> CreateTagAsync(CreateTagDto dto)
    {
        var validation = await _createValidator.ValidateAsync(dto, o => o.IncludeAllRuleSets());
        if (!validation.IsValid)
        {
            return ServiceResult<TagDto>.Invalid(validation.ToDictionary().AsReadOnly());
        }

        var name = dto.Name.Trim();
        var tag = Tag.Create(name, Slug.Generate(name, TagRules.SlugMaxLength), _clock.GetUtcNow().UtcDateTime);

        try
        {
            var created = await _tagRepository.AddAsync(tag);
            return ServiceResult<TagDto>.Success(MapToDto(created));
        }
        catch (DuplicateSlugException)
        {
            // Another request created the same tag after validation ran.
            return ServiceResult<TagDto>.Invalid(new Dictionary<string, string[]>
            {
                [nameof(CreateTagDto.Name)] = new[] { DuplicateTagMessage }
            });
        }
    }

    public Task<bool> DeleteTagAsync(int id) => _tagRepository.DeleteAsync(id);

    private static TagDto MapToDto(Tag tag) => new()
    {
        Id = tag.Id,
        Name = tag.Name,
        Slug = tag.Slug
    };
}
