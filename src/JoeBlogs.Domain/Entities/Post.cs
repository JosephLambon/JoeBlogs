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

    public PostType PostType => Content.Length > 2000 ? PostType.Long : PostType.Short;

    public ICollection<PostTag> PostTags { get; set; } = new List<PostTag>();
}
