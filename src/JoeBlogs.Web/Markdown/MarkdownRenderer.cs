using AngleSharp.Dom;
using Ganss.Xss;
using Markdig;

namespace JoeBlogs.Web.Markdown;

/// <summary>
/// Single shared Markdown pipeline. Every render is passed through an
/// allow-list HTML sanitiser, so raw HTML in post content cannot inject
/// scripts, event handlers, javascript: URLs, forms, inline styles or ids
/// that clash with the page. Iframes are kept only when they point at an
/// HTTPS YouTube or Vimeo player, with a restricted permission list.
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

    // Markdig's MediaLinks extension turns Vimeo links into player.vimeo.com/video/… iframes.
    private const string VimeoPlayerHost = "player.vimeo.com";

    // Permissions-Policy features YouTube's own embed snippet asks for, minus anything sensitive.
    private static readonly HashSet<string> AllowedIframePermissions = new(StringComparer.OrdinalIgnoreCase)
    {
        "accelerometer", "autoplay", "clipboard-write", "encrypted-media",
        "fullscreen", "gyroscope", "picture-in-picture", "web-share"
    };

    private static readonly string[] IframeOnlyAttributes =
    {
        "allow", "allowfullscreen", "frameborder", "referrerpolicy"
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

        // Inline styles allow overlays and tracking images. Only Markdig's table
        // column alignment survives (style is also dropped from non-table cells below).
        sanitizer.AllowedCssProperties.Clear();
        sanitizer.AllowedCssProperties.Add("text-align");

        // Links Markdown commonly produces besides http(s): email autolinks and phone numbers.
        sanitizer.AllowedSchemes.Add("mailto");
        sanitizer.AllowedSchemes.Add("tel");

        // Markdig MediaLinks: ![clip](x.mp4) / ![song](x.mp3) become <video>/<audio>.
        foreach (var tag in new[] { "video", "audio", "source" })
        {
            sanitizer.AllowedTags.Add(tag);
        }
        sanitizer.AllowedAttributes.Add("loading");
        sanitizer.AllowedAttributes.Add("controls");
        sanitizer.AllowedAttributes.Add("type");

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

        if (element.HasAttribute("style") && name is not ("th" or "td"))
        {
            element.RemoveAttribute("style");
        }

        var id = element.GetAttribute("id");
        if (id is not null && !IsAllowedId(name, id))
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

    // Ids survive only on Markdig footnotes and on headings, and never as an id the page itself uses.
    private static bool IsAllowedId(string elementName, string id)
    {
        if (IsFootnoteId(elementName, id))
        {
            return true;
        }

        if (!HeadingTags.Contains(elementName))
        {
            return false;
        }

        if (ReservedIds.Contains(id))
        {
            return false;
        }

        return !id.StartsWith("blazor", StringComparison.OrdinalIgnoreCase)
            && !id.StartsWith("components-", StringComparison.OrdinalIgnoreCase);
    }

    // Markdig footnotes: <a id="fnref:1" class="footnote-ref"> and <li id="fn:1">.
    private static bool IsFootnoteId(string elementName, string id) =>
        (elementName == "a" && FootnoteRefId.IsMatch(id)) || (elementName == "li" && FootnoteId.IsMatch(id));

    private static readonly System.Text.RegularExpressions.Regex FootnoteRefId = new(@"^fnref:\d+$");
    private static readonly System.Text.RegularExpressions.Regex FootnoteId = new(@"^fn:\d+$");

    internal static bool IsAllowedIframeSource(string? src)
    {
        if (string.IsNullOrWhiteSpace(src)
            || !Uri.TryCreate(src, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || !string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        return (AllowedIframeHosts.Contains(uri.Host) && uri.AbsolutePath.StartsWith("/embed/", StringComparison.Ordinal))
            || (string.Equals(uri.Host, VimeoPlayerHost, StringComparison.OrdinalIgnoreCase)
                && uri.AbsolutePath.StartsWith("/video/", StringComparison.Ordinal));
    }
}
