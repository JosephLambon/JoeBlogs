using FluentValidation;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Exceptions;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Application.Validation;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Domain.Rules;

namespace JoeBlogs.Application.Services;

public class PostService : IPostService
{
    private const int MaxSlugSuffix = 1000;
    private const int MaxSaveAttempts = 3;

    private readonly IPostRepository _postRepository;
    private readonly IValidator<CreatePostDto> _createValidator;
    private readonly IValidator<UpdatePostDto> _updateValidator;
    private readonly TimeProvider _clock;

    public PostService(
        IPostRepository postRepository,
        IValidator<CreatePostDto> createValidator,
        IValidator<UpdatePostDto> updateValidator,
        TimeProvider clock)
    {
        _postRepository = postRepository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _clock = clock;
    }

    public async Task<IReadOnlyList<PostDayGroupDto>> GetPublishedPostsByDayAsync(string? tagSlug = null)
    {
        var posts = await _postRepository.GetPublishedAsync(tagSlug);
        return posts
            .Where(p => p.PublishedAt.HasValue)
            .GroupBy(p => DateOnly.FromDateTime(p.PublishedAt!.Value))
            .OrderByDescending(g => g.Key)
            .Select(g => new PostDayGroupDto(
                g.Key,
                g.OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.Id).Select(MapToSummaryDto).ToList()))
            .ToList();
    }

    public async Task<PublishedPostDto?> GetPublishedPostBySlugAsync(string slug)
    {
        var post = await _postRepository.GetPublishedBySlugAsync(slug);
        if (post is null)
        {
            return null;
        }

        var (older, newer) = await _postRepository.GetPublishedNeighboursAsync(post);
        return new PublishedPostDto(MapToDto(post), older, newer);
    }

    public async Task<IReadOnlyList<PostSummaryDto>> GetAllPostsAsync()
    {
        var posts = await _postRepository.GetAllAsync();
        return posts.Select(MapToSummaryDto).ToList();
    }

    public async Task<UpdatePostDto?> GetPostForEditAsync(int id)
    {
        var post = await _postRepository.GetByIdAsync(id);
        return post is null
            ? null
            : new UpdatePostDto
            {
                Id = post.Id,
                Title = post.Title,
                Content = post.Content,
                DisplayInFull = post.DisplayInFull,
                IsPublished = post.IsPublished,
                TagIds = post.PostTags.Select(pt => pt.TagId).ToList(),
                FrozenSlug = post.IsSlugFrozen ? post.Slug : null
            };
    }

    public async Task<string> GetSlugPreviewAsync(string title, int? postId) =>
        string.IsNullOrEmpty(Slug.Generate(title, PostRules.SlugMaxLength))
            ? string.Empty
            : await GenerateUniqueSlugAsync(title.Trim(), excludingPostId: postId);

    public async Task<ServiceResult<PostDto>> CreatePostAsync(CreatePostDto dto)
    {
        var validation = await _createValidator.ValidateAsync(dto, o => o.IncludeAllRuleSets());
        if (!validation.IsValid)
        {
            return ServiceResult<PostDto>.Invalid(validation.ToDictionary().AsReadOnly());
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        var title = dto.Title.Trim();
        var tagIds = dto.TagIds.Distinct().ToList();

        // The slug check and the insert are not atomic: if a concurrent save takes
        // the slug in between, pick the next free one and try again.
        for (var attempt = 1; attempt <= MaxSaveAttempts; attempt++)
        {
            var slug = await GenerateUniqueSlugAsync(title, excludingPostId: null);
            var post = Post.Create(title, slug, dto.Content, dto.DisplayInFull, now);
            if (dto.IsPublished)
            {
                post.Publish(now);
            }

            try
            {
                var saved = await _postRepository.AddAsync(post, tagIds);
                return ServiceResult<PostDto>.Success(MapToDto(saved));
            }
            catch (DuplicateSlugException)
            {
            }
        }

        return SlugConflict();
    }

    public async Task<ServiceResult<PostDto>> UpdatePostAsync(UpdatePostDto dto)
    {
        var validation = await _updateValidator.ValidateAsync(dto, o => o.IncludeAllRuleSets());
        if (!validation.IsValid)
        {
            return ServiceResult<PostDto>.Invalid(validation.ToDictionary().AsReadOnly());
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        var title = dto.Title.Trim();
        var tagIds = dto.TagIds.Distinct().ToList();

        // Each attempt starts from the stored post. If a concurrent save takes the
        // chosen slug between the check and the update, the retry picks the next one.
        for (var attempt = 1; attempt <= MaxSaveAttempts; attempt++)
        {
            var post = await _postRepository.GetByIdAsync(dto.Id);
            if (post is null)
            {
                return ServiceResult<PostDto>.NotFound();
            }

            post.Edit(title, dto.Content, dto.DisplayInFull, now);

            // A never-published post follows its title; once published, the URL is fixed.
            var followsTitle = !post.IsSlugFrozen;
            if (followsTitle)
            {
                post.ChangeSlug(await GenerateUniqueSlugAsync(title, excludingPostId: post.Id));
            }

            if (dto.IsPublished)
            {
                post.Publish(now);
            }
            else
            {
                post.Unpublish();
            }

            try
            {
                var saved = await _postRepository.UpdateAsync(post, tagIds);
                return ServiceResult<PostDto>.Success(MapToDto(saved));
            }
            catch (DuplicateSlugException) when (followsTitle)
            {
            }
        }

        return SlugConflict();
    }

    private static ServiceResult<PostDto> SlugConflict() =>
        ServiceResult<PostDto>.Invalid(new Dictionary<string, string[]>
        {
            [nameof(PostInputDto.Title)] = new[] { "Another post was just saved with this title. Please try again." }
        });

    public Task<bool> DeletePostAsync(int id) => _postRepository.DeleteAsync(id);

    /// <summary>
    /// The slug for <paramref name="title"/>, or the first free "-2", "-3", … variant
    /// if another post already uses it.
    /// </summary>
    private async Task<string> GenerateUniqueSlugAsync(string title, int? excludingPostId)
    {
        var baseSlug = Slug.Generate(title, PostRules.SlugMaxLength);
        if (!await _postRepository.SlugExistsAsync(baseSlug, excludingPostId))
        {
            return baseSlug;
        }

        for (var n = 2; n <= MaxSlugSuffix; n++)
        {
            var candidate = Slug.WithSuffix(baseSlug, n, PostRules.SlugMaxLength);
            if (!await _postRepository.SlugExistsAsync(candidate, excludingPostId))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException($"Could not find a free slug for '{baseSlug}'.");
    }

    private static PostDto MapToDto(Post post) => new()
    {
        Id = post.Id,
        PostType = post.PostType,
        Title = post.Title,
        Slug = post.Slug,
        Content = post.Content,
        DisplayInFull = post.DisplayInFull,
        IsPublished = post.IsPublished,
        PublishedAt = post.PublishedAt,
        IsSlugFrozen = post.IsSlugFrozen,
        CreatedAt = post.CreatedAt,
        UpdatedAt = post.UpdatedAt,
        ReadTimeMinutes = ReadTime.Minutes(post.Content),
        Tags = MapTags(post)
    };

    private static PostSummaryDto MapToSummaryDto(Post post)
    {
        var (displayContent, isTruncated) = Excerpt.Generate(post.Content, post.DisplayInFull);
        return new PostSummaryDto
        {
            Id = post.Id,
            PostType = post.PostType,
            Title = post.Title,
            Slug = post.Slug,
            DisplayContent = displayContent,
            IsTruncated = isTruncated,
            DisplayInFull = post.DisplayInFull,
            IsPublished = post.IsPublished,
            PublishedAt = post.PublishedAt,
            ReadTimeMinutes = ReadTime.Minutes(post.Content),
            Tags = MapTags(post)
        };
    }

    private static List<TagDto> MapTags(Post post) => post.PostTags
        .Select(pt => new TagDto { Id = pt.Tag.Id, Name = pt.Tag.Name, Slug = pt.Tag.Slug })
        .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
        .ToList();
}
