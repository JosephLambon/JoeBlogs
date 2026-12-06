namespace JoeBlogs.Domain.Rules;

public static class Excerpt
{
    private const string Ellipsis = " …";

    public static (string DisplayContent, bool IsTruncated) Generate(
        string content,
        bool displayInFull,
        int maxChars = PostRules.LongPostThreshold)
    {
        if (displayInFull || content.Length <= maxChars)
        {
            return (content, false);
        }

        var cut = FindLastWhitespace(content, maxChars);
        if (cut < 0)
        {
            cut = maxChars;
        }

        // Never cut through the middle of an HTML tag. Elements left open by the
        // cut are closed by the HTML sanitiser in MarkdownRenderer.
        cut = BackOffIfInsideTag(content, cut);

        while (cut > 0 && char.IsWhiteSpace(content[cut - 1]))
        {
            cut--;
        }

        return (content[..cut] + Ellipsis, true);
    }

    private static int FindLastWhitespace(string content, int maxChars)
    {
        for (var i = maxChars - 1; i >= 0; i--)
        {
            if (char.IsWhiteSpace(content[i]))
            {
                return i;
            }
        }
        return -1;
    }

    private static int BackOffIfInsideTag(string content, int cut)
    {
        if (cut <= 0)
        {
            return cut;
        }

        // An HTML comment open at the cut would hide the rest of the excerpt.
        var lastComment = content.LastIndexOf("<!--", cut - 1, StringComparison.Ordinal);
        if (lastComment >= 0)
        {
            var commentEnd = content.IndexOf("-->", lastComment + 4, StringComparison.Ordinal);
            if (commentEnd < 0 || commentEnd + 3 > cut)
            {
                return lastComment;
            }
        }

        var lastOpen = content.LastIndexOf('<', cut - 1);
        if (lastOpen < 0 || !StartsTag(content, lastOpen))
        {
            // No '<', or a bare one such as "x < 5" or "a<b`": not inside a tag.
            return cut;
        }

        var nextClose = content.IndexOf('>', lastOpen);
        if (nextClose < 0)
        {
            // Never closed anywhere, so it is text such as "i<n", not a tag.
            return cut;
        }

        return nextClose >= cut ? lastOpen : cut;
    }

    /// <summary>True when the text at <paramref name="index"/> looks like the start of a tag: &lt;name, &lt;/name or &lt;!.</summary>
    private static bool StartsTag(string content, int index) =>
        TagStart.IsMatch(content.AsSpan(index, Math.Min(content.Length - index, 64)));

    private static readonly System.Text.RegularExpressions.Regex TagStart =
        new(@"^(<!|</?[A-Za-z][A-Za-z0-9-]*(?=[\s/>]|$))");
}
