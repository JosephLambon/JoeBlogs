namespace JoeBlogs.Domain.Rules;

/// <summary>Single source of truth for post-related limits.</summary>
public static class PostRules
{
    /// <summary>
    /// Posts whose content is longer than this are <see cref="Entities.PostType.Long"/>
    /// and are truncated on the home page unless displayed in full.
    /// </summary>
    public const int LongPostThreshold = 2000;

    public const int TitleMaxLength = 200;

    public const int SlugMaxLength = 200;
}

/// <summary>Single source of truth for tag-related limits.</summary>
public static class TagRules
{
    public const int NameMaxLength = 50;

    public const int SlugMaxLength = 100;
}
