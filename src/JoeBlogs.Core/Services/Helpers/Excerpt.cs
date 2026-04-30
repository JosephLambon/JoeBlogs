namespace JoeBlogs.Core.Services;

public static class Excerpt
{
    private const string Ellipsis = " …";

    public static (string DisplayContent, bool IsTruncated) Generate(
        string content,
        bool displayInFull,
        int maxChars = 2000)
    {
        if (displayInFull || content.Length <= maxChars)
        {
            return (content, false);
        }

        var lastWhitespace = -1;
        for (var i = maxChars - 1; i >= 0; i--)
        {
            if (char.IsWhiteSpace(content[i]))
            {
                lastWhitespace = i;
                break;
            }
        }

        var cut = lastWhitespace >= 0 ? lastWhitespace : maxChars;
        return (content[..cut] + Ellipsis, true);
    }
}
