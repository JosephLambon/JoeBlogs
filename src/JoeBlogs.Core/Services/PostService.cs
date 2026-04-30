using JoeBlogs.Core.DTOs;
using JoeBlogs.Core.Interfaces;
using JoeBlogs.Core.Models;

namespace JoeBlogs.Core.Services;

public class PostService
{
    private readonly IPostRepository _postRepository;
    private readonly ITagRepository _tagRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PostService(IPostRepository postRepository, ITagRepository tagRepository, IUnitOfWork unitOfWork)
    {
        _postRepository = postRepository;
        _tagRepository = tagRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PostSummaryDto>> GetPublishedPostsAsync()
    {
        var posts = await _postRepository.GetAllPublishedAsync();
        return posts.Select(MapToSummaryDto).ToList();
    }

    public async Task<IReadOnlyList<PostSummaryDto>> GetPublishedPostsByTagAsync(string tagSlug)
    {
        var posts = await _postRepository.GetPublishedByTagAsync(tagSlug);
        return posts.Select(MapToSummaryDto).ToList();
    }

    public async Task<PostDto?> GetPostBySlugAsync(string slug)
    {
        var post = await _postRepository.GetBySlugAsync(slug);
        return post is null ? null : MapToDto(post);
    }

    public async Task<PostDto?> GetPostByIdAsync(int id)
    {
        var post = await _postRepository.GetByIdAsync(id);
        return post is null ? null : MapToDto(post);
    }

    public async Task<IReadOnlyList<PostSummaryDto>> GetAllPostsAsync()
    {
        var posts = await _postRepository.GetAllAsync();
        return posts.Select(MapToSummaryDto).ToList();
    }

    public async Task<PostDto> CreatePostAsync(CreatePostDto dto)
    {
        var now = DateTime.UtcNow;
        var post = new Post
        {
            Title = dto.Title,
            Slug = Slug.GenerateSlug(dto.Title),
            Content = dto.Content,
            DisplayInFull = dto.DisplayInFull,
            IsPublished = dto.IsPublished,
            PublishedAt = dto.IsPublished ? now : null,
            CreatedAt = now,
            UpdatedAt = now
        };

        if (dto.TagIds.Count > 0)
        {
            foreach (var tagId in dto.TagIds)
            {
                var tag = await _tagRepository.GetByIdAsync(tagId);
                if (tag is not null)
                {
                    post.PostTags.Add(new PostTag { TagId = tag.Id });
                }
            }
        }

        var created = await _postRepository.AddAsync(post);
        await _unitOfWork.SaveChangesAsync();

        // Re-fetch to get fully populated entity with Tag navigation properties
        var fetched = await _postRepository.GetByIdAsync(created.Id);
        return MapToDto(fetched!);
    }

    public async Task<PostDto?> UpdatePostAsync(UpdatePostDto dto)
    {
        var post = await _postRepository.GetByIdAsync(dto.Id);
        if (post is null) return null;

        var wasPublished = post.IsPublished;
        post.Title = dto.Title;
        post.Slug = Slug.GenerateSlug(dto.Title);
        post.Content = dto.Content;
        post.DisplayInFull = dto.DisplayInFull;
        post.IsPublished = dto.IsPublished;
        post.UpdatedAt = DateTime.UtcNow;

        if (dto.IsPublished && !wasPublished)
        {
            post.PublishedAt = DateTime.UtcNow;
        }

        post.PostTags.Clear();
        foreach (var tagId in dto.TagIds)
        {
            var tag = await _tagRepository.GetByIdAsync(tagId);
            if (tag is not null)
            {
                post.PostTags.Add(new PostTag { PostId = post.Id, TagId = tag.Id });
            }
        }

        await _postRepository.UpdateAsync(post);
        await _unitOfWork.SaveChangesAsync();

        // Re-fetch to get fully populated entity with Tag navigation properties
        var fetched = await _postRepository.GetByIdAsync(post.Id);
        return MapToDto(fetched!);
    }

    public async Task<bool> DeletePostAsync(int id)
    {
        var post = await _postRepository.GetByIdAsync(id);
        if (post is null) return false;

        await _postRepository.DeleteAsync(post);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    private static PostDto MapToDto(Post post)
    {
        return new PostDto
        {
            Id = post.Id,
            PostType = post.PostType,
            Title = post.Title,
            Slug = post.Slug,
            Content = post.Content,
            DisplayInFull = post.DisplayInFull,
            IsPublished = post.IsPublished,
            PublishedAt = post.PublishedAt,
            CreatedAt = post.CreatedAt,
            UpdatedAt = post.UpdatedAt,
            ReadTimeMinutes = CalculateReadTime(post.Content),
            Tags = post.PostTags.Select(pt => new TagDto
            {
                Id = pt.Tag.Id,
                Name = pt.Tag.Name,
                Slug = pt.Tag.Slug
            }).ToList()
        };
    }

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
            ReadTimeMinutes = CalculateReadTime(post.Content),
            Tags = post.PostTags.Select(pt => new TagDto
            {
                Id = pt.Tag.Id,
                Name = pt.Tag.Name,
                Slug = pt.Tag.Slug
            }).ToList()
        };
    }

    private static int CalculateReadTime(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return 1;

        var wordCount = content.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries).Length;
        return Math.Max(1, wordCount / 200);
    }
}
