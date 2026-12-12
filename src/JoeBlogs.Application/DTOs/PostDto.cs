namespace JoeBlogs.Application.DTOs;

public class PostDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    /// <summary>True once first publication has fixed the slug (see <c>Post.IsSlugFrozen</c>).</summary>
    public bool IsSlugFrozen { get; set; }
    public int ReadTimeMinutes { get; set; }
    public List<TagDto> Tags { get; set; } = new();
}
