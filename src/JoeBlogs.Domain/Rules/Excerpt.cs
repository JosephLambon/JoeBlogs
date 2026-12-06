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

        var lastOpen = content.LastIndexOf('<', cut - 1);
        if (lastOpen < 0 || !StartsTag(content, lastOpen))
        {
            // No '<', or a bare one such as "x < 5": not inside a tag.
            return cut;
        }

        var nextClose = content.IndexOf('>', lastOpen);
        if (nextClose < 0 || nextClose >= cut)
        {
            return lastOpen;
        }

        return cut;
    }

    /// <summary>True when the '&lt;' at <paramref name="index"/> opens a tag, closing tag or comment.</summary>
    private static bool StartsTag(string content, int index)
    {
        if (index + 1 >= content.Length)
        {
            return true;
        }

        var next = content[index + 1];
        return char.IsAsciiLetter(next) || next is '/' or '!';
    }
}
