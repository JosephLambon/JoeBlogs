using System.ComponentModel.DataAnnotations;

namespace JoeBlogs.Core.DTOs;

public class CreateTagDto
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;
}
