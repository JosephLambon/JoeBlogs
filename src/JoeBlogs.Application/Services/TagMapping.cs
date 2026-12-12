using JoeBlogs.Application.DTOs;
using JoeBlogs.Domain.Entities;

namespace JoeBlogs.Application.Services;

internal static class TagMapping
{
    public static TagDto ToDto(this Tag tag, int postCount = 0) => new()
    {
        Id = tag.Id,
        Name = tag.Name,
        Slug = tag.Slug,
        PostCount = postCount
    };
}
