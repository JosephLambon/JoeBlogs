using System.ComponentModel.DataAnnotations;

namespace JoeBlogs.Application.DTOs;

public class UpdatePostDto
{
    [Required]
    public int Id { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    public bool DisplayInFull { get; set; }

    public bool IsPublished { get; set; }

    public List<int> TagIds { get; set; } = new();
}
