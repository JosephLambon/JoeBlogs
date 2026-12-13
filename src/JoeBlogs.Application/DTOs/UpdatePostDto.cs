namespace JoeBlogs.Application.DTOs;

public sealed record UpdatePostDto : PostInputDto
{
    public int Id { get; set; }
}
