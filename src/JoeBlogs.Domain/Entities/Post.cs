using JoeBlogs.Domain.Rules;

namespace JoeBlogs.Domain.Entities;

public class Post
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool DisplayInFull { get; set; }
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<PostTag> PostTags { get; set; } = new List<PostTag>();

    /// <summary>Derived from content length; never stored or admin-controlled.</summary>
    public PostType PostType => Content.Length > PostRules.LongPostThreshold ? PostType.Long : PostType.Short;

    /// <summary>
    /// Once a post has been published its URL may have been shared, so the slug
    /// stays fixed from then on, even if the post is later unpublished or renamed.
    /// </summary>
    public bool IsSlugFrozen => PublishedAt is not null;

    public static Post Create(string title, string slug, string content, bool displayInFull, DateTime now) => new()
    {
        Title = title,
        Slug = slug,
        Content = content,
        DisplayInFull = displayInFull,
        CreatedAt = now,
        UpdatedAt = now
    };

    public void Edit(string title, string content, bool displayInFull, DateTime now)
    {
        Title = title;
        Content = content;
        DisplayInFull = displayInFull;
        UpdatedAt = now;
    }

    public void ChangeSlug(string slug)
    {
        if (IsSlugFrozen)
        {
            throw new InvalidOperationException("The slug of a post that has been published cannot change.");
        }
        Slug = slug;
    }

    public void Publish(DateTime now)
    {
        if (IsPublished)
        {
            return;
        }
        IsPublished = true;
        PublishedAt = now;
    }

    public void Unpublish() => IsPublished = false;
}
