using System.ComponentModel.DataAnnotations;

namespace JoeBlogs.Core.DTOs;

public class CreatePostDto
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [StringLength(500)]
    public string Summary { get; set; } = string.Empty;

    public bool IsPublished { get; set; }

    public List<int> TagIds { get; set; } = new();
}
