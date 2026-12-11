using System.Globalization;
using FluentAssertions;
using Microsoft.Playwright;

namespace JoeBlogs.E2E.Tests.Infrastructure;

/// <summary>Checks the rendered size of Markdown headings against the title above them.</summary>
public static class HeadingScale
{
    /// <summary>Post content with one heading per level the check measures.</summary>
    public const string Markdown = """
        # One

        Text.

        ## Two

        Text.

        ### Three

        Text.

        #### Four

        Text.

        ##### Five

        Text.

        ###### Six

        Text.
        """;

    // Each level must be at least 5% smaller than the one above it to read as a step down.
    private const double MinStep = 1.05;

    /// <summary>
    /// Asserts the body's h1 is smaller than <paramref name="title"/> and h1 → h6 each step down visibly.
    /// </summary>
    public static async Task ShouldStepDownBelowTitleAsync(ILocator title, ILocator body)
    {
        var titleSize = await FontSizeAsync(title);
        var sizes = new List<double>();
        foreach (var level in new[] { "h1", "h2", "h3", "h4", "h5", "h6" })
        {
            sizes.Add(await FontSizeAsync(body.Locator(level)));
        }

        sizes[0].Should().BeLessThan(titleSize, "a # heading must not compete with the post title");
        for (var i = 0; i < sizes.Count - 1; i++)
        {
            (sizes[i] / sizes[i + 1]).Should().BeGreaterThanOrEqualTo(MinStep,
                $"h{i + 1} ({sizes[i]}px) must be visibly larger than h{i + 2} ({sizes[i + 1]}px)");
        }
    }

    private static async Task<double> FontSizeAsync(ILocator element)
    {
        var size = await element.EvaluateAsync<string>("el => getComputedStyle(el).fontSize");
        return double.Parse(size.Replace("px", string.Empty), CultureInfo.InvariantCulture);
    }
}
