namespace JoeBlogs.Application.DTOs;

/// <summary>Published posts that share a publication date (UTC), newest first.</summary>
public sealed record PostDayGroupDto(DateOnly Date, IReadOnlyList<PostSummaryDto> Posts);
