namespace JoeBlogs.Web.Features;

/// <summary>
/// On/off switches for features still being rolled out, bound from the <c>Features</c>
/// configuration section. Read through <c>IOptionsMonitor</c> so a changed setting applies
/// to the next page without a restart.
/// </summary>
public class FeatureOptions
{
    public const string SectionName = "Features";

    /// <summary>
    /// The post editor's Write / Split / Preview modes, with a live "as published" preview
    /// beside the Markdown (Split, the default) and a wider editing area.
    /// </summary>
    public bool SideBySidePreview { get; set; }
}
