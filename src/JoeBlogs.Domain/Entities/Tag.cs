namespace JoeBlogs.Domain.Entities;

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public ICollection<PostTag> PostTags { get; set; } = new List<PostTag>();

    public static Tag Create(string name, string slug, DateTime now) => new()
    {
        Name = name,
        Slug = slug,
        CreatedAt = now
    };
}
