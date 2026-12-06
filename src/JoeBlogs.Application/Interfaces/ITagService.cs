using JoeBlogs.Application.DTOs;

namespace JoeBlogs.Application.Interfaces;

public interface ITagService
{
    Task<IReadOnlyList<TagDto>> GetAllTagsAsync();
    Task<IReadOnlyList<TagDto>> GetAllTagsWithCountsAsync();
    Task<ServiceResult<TagDto>> CreateTagAsync(CreateTagDto dto);
    Task<bool> DeleteTagAsync(int id);
}
