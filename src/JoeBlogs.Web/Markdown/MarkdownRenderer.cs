using AngleSharp.Dom;
using Ganss.Xss;
using Markdig;

namespace JoeBlogs.Web.Markdown;

/// <summary>
/// Single shared Markdown pipeline. Every render is passed through an
/// allow-list HTML sanitiser, so raw HTML in post content cannot inject
/// scripts, event handlers or javascript: URLs. Iframes are kept only when
/// they point at an HTTPS YouTube embed.
/// </summary>
public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .Build();

    private static readonly HashSet<string> AllowedIframeHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "www.youtube.com",
        "youtube.com",
        "www.youtube-nocookie.com",
        "youtube-nocookie.com"
    };

    private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

    public static string Render(string source)
    {
        if (string.IsNullOrEmpty(source))
        {
            return string.Empty;
        }

        var html = Markdig.Markdown.ToHtml(source, Pipeline);
        return Sanitizer.Sanitize(html);
    }

    private static HtmlSanitizer CreateSanitizer()
    {
        var sanitizer = new HtmlSanitizer();

        // Markdig emits heading ids (AutoIdentifiers) and code-language classes.
        sanitizer.AllowedAttributes.Add("id");
        sanitizer.AllowedAttributes.Add("class");

        sanitizer.AllowedTags.Add("iframe");
        foreach (var attribute in new[] { "src", "width", "height", "title", "allow", "allowfullscreen", "frameborder", "referrerpolicy", "loading" })
        {
            sanitizer.AllowedAttributes.Add(attribute);
        }

        sanitizer.PostProcessNode += (_, e) =>
        {
            if (e.Node is IElement element
                && element.LocalName.Equals("iframe", StringComparison.OrdinalIgnoreCase)
                && !IsAllowedIframeSource(element.GetAttribute("src")))
            {
                element.Remove();
            }
        };

        return sanitizer;
    }

    internal static bool IsAllowedIframeSource(string? src)
    {
        if (string.IsNullOrWhiteSpace(src)
            || !Uri.TryCreate(src, UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttps
            && uri.IsDefaultPort
            && AllowedIframeHosts.Contains(uri.Host)
            && uri.AbsolutePath.StartsWith("/embed/", StringComparison.Ordinal);
    }
}
