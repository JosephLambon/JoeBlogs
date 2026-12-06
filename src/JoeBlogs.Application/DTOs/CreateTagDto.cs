using System.ComponentModel.DataAnnotations;

namespace JoeBlogs.Application.DTOs;

public class CreateTagDto
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;
}
