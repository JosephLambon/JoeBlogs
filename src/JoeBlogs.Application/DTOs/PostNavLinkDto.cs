namespace JoeBlogs.Application.DTOs;

/// <summary>A lightweight link to another post (for older/newer navigation).</summary>
public sealed record PostNavLinkDto(string Title, string Slug);
