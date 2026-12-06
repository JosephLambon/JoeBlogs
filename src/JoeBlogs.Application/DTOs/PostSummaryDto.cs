using JoeBlogs.Domain.Entities;

namespace JoeBlogs.Application.DTOs;

public class PostSummaryDto
{
    public int Id { get; set; }
    public PostType PostType { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string DisplayContent { get; set; } = string.Empty;
    public bool IsTruncated { get; set; }
    public bool DisplayInFull { get; set; }
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int ReadTimeMinutes { get; set; }
    public List<TagDto> Tags { get; set; } = new();
}
