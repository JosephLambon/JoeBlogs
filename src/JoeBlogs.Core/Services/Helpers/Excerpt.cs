using System.Text.RegularExpressions;

namespace JoeBlogs.Core.Services;

public static class Excerpt
{
    private const string Ellipsis = " …";

    private static readonly HashSet<string> VoidElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "area", "base", "br", "col", "embed", "hr", "img", "input",
        "link", "meta", "source", "track", "wbr"
    };

    private static readonly Regex TagRegex = new(
        @"<\s*(/?)([a-zA-Z][a-zA-Z0-9]*)\b[^>]*?(/?)\s*>",
        RegexOptions.Compiled);

    public static (string DisplayContent, bool IsTruncated) Generate(
        string content,
        bool displayInFull,
        int maxChars = 2000)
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

        cut = BackOffIfInsideTag(content, cut);
        cut = BackOffUntilBalanced(content, cut);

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
        if (lastOpen < 0)
        {
            return cut;
        }

        var nextClose = content.IndexOf('>', lastOpen);
        if (nextClose < 0 || nextClose >= cut)
        {
            return lastOpen;
        }

        return cut;
    }

    private static int BackOffUntilBalanced(string content, int cut)
    {
        while (cut > 0)
        {
            var prefix = content[..cut];
            var stack = new Stack<(string Name, int Position)>();

            foreach (Match m in TagRegex.Matches(prefix))
            {
                var isClose = m.Groups[1].Value == "/";
                var name = m.Groups[2].Value;
                var selfClose = m.Groups[3].Value == "/";

                if (VoidElements.Contains(name) || selfClose)
                {
                    continue;
                }

                if (isClose)
                {
                    if (stack.Count > 0 && stack.Peek().Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    {
                        stack.Pop();
                    }
                }
                else
                {
                    stack.Push((name, m.Index));
                }
            }

            if (stack.Count == 0)
            {
                return cut;
            }

            var earliest = stack.ToArray()[^1].Position;
            if (earliest >= cut)
            {
                return 0;
            }
            cut = earliest;
        }

        return cut;
    }
}
