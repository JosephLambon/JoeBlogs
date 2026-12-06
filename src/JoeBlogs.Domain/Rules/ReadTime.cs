namespace JoeBlogs.Domain.Rules;

public static class ReadTime
{
    public const int WordsPerMinute = 200;

    /// <summary>Estimated reading time in whole minutes; never less than one.</summary>
    public static int Minutes(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return 1;
        }

        var wordCount = content.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries).Length;
        return Math.Max(1, wordCount / WordsPerMinute);
    }
}
