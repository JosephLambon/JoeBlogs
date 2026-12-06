using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace JoeBlogs.Domain.Rules;

public static partial class Slug
{
    /// <summary>
    /// Builds a URL-friendly slug: lowercase ASCII letters, digits and single
    /// hyphens. Accents are folded ("Café" → "cafe"), and '#' / '+' are spelled
    /// out so "C#" and "C++" do not both collapse to "c". Returns an empty
    /// string when the input has nothing usable (e.g. "!!!"). The result is cut
    /// to at most <paramref name="maxLength"/> characters.
    /// </summary>
    public static string Generate(string text, int maxLength = int.MaxValue)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var slug = RemoveDiacritics(text).ToLowerInvariant();
        slug = slug.Replace("#", "sharp").Replace("+", "plus");
        slug = NonSlugChars().Replace(slug, "");
        slug = Whitespace().Replace(slug, "-");
        slug = Hyphens().Replace(slug, "-").Trim('-');
        if (slug.Length > maxLength)
        {
            slug = slug[..maxLength].TrimEnd('-');
        }
        return slug;
    }

    /// <summary>
    /// Appends "-{number}" to <paramref name="baseSlug"/>, trimming the base so the
    /// result never exceeds <paramref name="maxLength"/>.
    /// </summary>
    public static string WithSuffix(string baseSlug, int number, int maxLength)
    {
        var suffix = "-" + number.ToString(CultureInfo.InvariantCulture);
        var room = Math.Max(0, maxLength - suffix.Length);
        var trimmedBase = baseSlug.Length > room ? baseSlug[..room] : baseSlug;
        return trimmedBase.TrimEnd('-') + suffix;
    }

    private static string RemoveDiacritics(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    [GeneratedRegex(@"[^a-z0-9\s-]")]
    private static partial Regex NonSlugChars();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"-+")]
    private static partial Regex Hyphens();
}
