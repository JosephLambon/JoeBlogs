namespace JoeBlogs.Application.DTOs;

public class CreateTagDto
{
    public string Name { get; set; } = string.Empty;

    /// <summary>The name as it is validated and saved: trimmed.</summary>
    public string NormalizedName => (Name ?? string.Empty).Trim();
}
