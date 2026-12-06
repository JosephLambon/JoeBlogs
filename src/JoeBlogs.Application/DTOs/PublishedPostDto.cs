namespace JoeBlogs.Application.DTOs;

/// <summary>A published post plus links to its older and newer neighbours.</summary>
public sealed record PublishedPostDto(PostDto Post, PostNavLinkDto? Older, PostNavLinkDto? Newer);
