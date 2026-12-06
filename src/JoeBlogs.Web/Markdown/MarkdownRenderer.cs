using AngleSharp.Dom;
using Ganss.Xss;
using Markdig;

namespace JoeBlogs.Web.Markdown;

/// <summary>
/// Single shared Markdown pipeline. Every render is passed through an
/// allow-list HTML sanitiser, so raw HTML in post content cannot inject
/// scripts, event handlers, javascript: URLs, forms, inline styles or ids
/// that clash with the page. Iframes are kept only when they point at an
/// HTTPS YouTube embed, with a restricted permission list.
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

    // Permissions-Policy features YouTube's own embed snippet asks for, minus anything sensitive.
    private static readonly HashSet<string> AllowedIframePermissions = new(StringComparer.OrdinalIgnoreCase)
    {
        "accelerometer", "autoplay", "clipboard-write", "encrypted-media",
        "fullscreen", "gyroscope", "picture-in-picture", "web-share"
    };

    private static readonly string[] IframeOnlyAttributes =
    {
        "allow", "allowfullscreen", "frameborder", "referrerpolicy", "loading"
    };

    // Class names Markdig emits; anything else could borrow the site's own styles.
    private static readonly string[] AllowedClassPrefixes =
    {
        "language-", "task-list", "contains-task-list", "math", "mermaid", "footnote"
    };

    private static readonly HashSet<string> HeadingTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "h1", "h2", "h3", "h4", "h5", "h6"
    };

    private static readonly HashSet<string> ReservedIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "top", "blazor-error-ui", "components-reconnect-modal", "app"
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

        // No forms: posts must never collect input (credential phishing).
        foreach (var tag in new[] { "form", "button", "select", "option", "optgroup", "textarea", "fieldset", "legend", "label", "datalist", "output" })
        {
            sanitizer.AllowedTags.Remove(tag);
        }

        // No inline styles: they allow overlays and tracking images.
        sanitizer.AllowedAttributes.Remove("style");
        sanitizer.AllowedCssProperties.Clear();

        // Markdig emits heading ids (AutoIdentifiers) and code-language / task-list classes;
        // both are filtered per element below.
        sanitizer.AllowedAttributes.Add("id");
        sanitizer.AllowedAttributes.Add("class");

        sanitizer.AllowedTags.Add("iframe");
        sanitizer.AllowedAttributes.Add("src");
        foreach (var attribute in IframeOnlyAttributes.Append("width").Append("height").Append("title"))
        {
            sanitizer.AllowedAttributes.Add(attribute);
        }

        sanitizer.PostProcessNode += (_, e) =>
        {
            if (e.Node is IElement element)
            {
                Restrict(element);
            }
        };

        return sanitizer;
    }

    private static void Restrict(IElement element)
    {
        var name = element.LocalName;

        if (name.Equals("iframe", StringComparison.OrdinalIgnoreCase))
        {
            if (!IsAllowedIframeSource(element.GetAttribute("src")))
            {
                element.Remove();
                return;
            }

            var allow = element.GetAttribute("allow");
            if (allow is not null)
            {
                var kept = allow.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(feature => AllowedIframePermissions.Contains(feature.Split(' ')[0]));
                element.SetAttribute("allow", string.Join("; ", kept));
            }
        }
        else
        {
            foreach (var attribute in IframeOnlyAttributes)
            {
                element.RemoveAttribute(attribute);
            }
        }

        if (name.Equals("input", StringComparison.OrdinalIgnoreCase))
        {
            // Only Markdig's read-only task-list checkboxes.
            if (!string.Equals(element.GetAttribute("type"), "checkbox", StringComparison.OrdinalIgnoreCase))
            {
                element.Remove();
                return;
            }
            element.SetAttribute("disabled", "disabled");
            element.RemoveAttribute("name");
            element.RemoveAttribute("value");
        }

        var id = element.GetAttribute("id");
        if (id is not null && (!HeadingTags.Contains(name) || ReservedIds.Contains(id)
                               || id.StartsWith("blazor", StringComparison.OrdinalIgnoreCase)
                               || id.StartsWith("components-", StringComparison.OrdinalIgnoreCase)))
        {
            element.RemoveAttribute("id");
        }

        var classes = element.GetAttribute("class");
        if (classes is not null)
        {
            var kept = classes.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(c => AllowedClassPrefixes.Any(p => c.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            if (kept.Count == 0)
            {
                element.RemoveAttribute("class");
            }
            else
            {
                element.SetAttribute("class", string.Join(' ', kept));
            }
        }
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
            && string.IsNullOrEmpty(uri.UserInfo)
            && AllowedIframeHosts.Contains(uri.Host)
            && uri.AbsolutePath.StartsWith("/embed/", StringComparison.Ordinal);
    }
}
