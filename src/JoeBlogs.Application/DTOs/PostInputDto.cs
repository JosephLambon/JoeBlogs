namespace JoeBlogs.Application.DTOs;

/// <summary>
/// Fields shared by the create and update post forms. Plain data: validation
/// rules live in <c>Validation/PostInputValidator</c>, not in attributes.
/// </summary>
public abstract class PostInputDto
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool DisplayInFull { get; set; }
    public bool IsPublished { get; set; }
    public List<int> TagIds { get; set; } = new();
}
