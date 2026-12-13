namespace JoeBlogs.Web.Site;

/// <summary>Public URL shapes: the page routes and the links that point at them.</summary>
public static class Links
{
    private const string PostPrefix = "/blog/";
    private const string TagPrefix = "/tag/";

    public const string PostRoute = PostPrefix + "{Slug}";
    public const string TagRoute = TagPrefix + "{Slug}";

    public static string Post(string slug) => PostPrefix + slug;
    public static string Tag(string slug) => TagPrefix + slug;
}
