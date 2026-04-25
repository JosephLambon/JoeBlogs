using JoeBlogs.Core.Models;

namespace JoeBlogs.Core.DTOs;

public class PostDto
{
    public int Id { get; set; }
    public PostType PostType { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int ReadTimeMinutes { get; set; }
    public List<TagDto> Tags { get; set; } = new();
}
