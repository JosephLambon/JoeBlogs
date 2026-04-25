namespace JoeBlogs.Core.Models;

public class Post
{
    public int Id { get; set; }
    public PostType PostType { get; set; } = PostType.Long;
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<PostTag> PostTags { get; set; } = new List<PostTag>();
}
