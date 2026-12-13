namespace JoeBlogs.Application.DTOs;

/// <summary>
/// Fields shared by the create and update post forms. Validation rules live in
/// <c>Validation/PostInputValidator</c>, not in attributes; the DTO adds only
/// <see cref="NormalizedTitle"/> and <see cref="Copy"/>.
/// A record, so <see cref="Copy"/> and the compiler's equality cover every field: a new
/// field can never be left out of a form snapshot. Note <c>==</c> compares
/// <see cref="TagIds"/> by reference; compare forms through the editor's
/// <c>PostSaveCoordinator</c>, which compares the tags by contents.
/// </summary>
public abstract record PostInputDto
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool DisplayInFull { get; set; }
    public bool IsPublished { get; set; }
    public List<int> TagIds { get; set; } = new();

    /// <summary>The title as it is validated and saved: trimmed.</summary>
    public string NormalizedTitle => (Title ?? string.Empty).Trim();

    /// <summary>A copy of every field that shares nothing mutable (the tag list) with this form.</summary>
    public PostInputDto Copy() => this with { TagIds = [.. TagIds] };
}
