using FluentAssertions;
using Microsoft.Playwright;

namespace JoeBlogs.E2E.Tests.Infrastructure;

/// <summary>Checks a Markdown image wider than the column shrinks to fit it, keeping its proportions.</summary>
public static class WideImage
{
    private const string Path = "/e2e/wide.svg";

    // Wider than any column the site has, so it overflows unless the CSS scales it down.
    private const int Width = 1691;
    private const int Height = 646;

    /// <summary>Post content showing the wide image.</summary>
    public const string Markdown = $"![Wide diagram]({Path})";

    /// <summary>Serves the image to <paramref name="page"/> (the app has no such file).</summary>
    public static Task ServeAsync(IPage page) =>
        page.RouteAsync($"**{Path}", route => route.FulfillAsync(new()
        {
            ContentType = "image/svg+xml",
            Body = $"""<svg xmlns="http://www.w3.org/2000/svg" width="{Width}" height="{Height}"><rect width="100%" height="100%"/></svg>""",
        }));

    /// <summary>Asserts the image in <paramref name="body"/> is no wider than <paramref name="body"/> and not distorted.</summary>
    public static async Task ShouldFitAsync(ILocator body)
    {
        var image = body.GetByRole(AriaRole.Img, new() { Name = "Wide diagram" });
        await image.EvaluateAsync("img => img.decode()");

        var bodyBox = (await body.BoundingBoxAsync())!;
        var imageBox = (await image.BoundingBoxAsync())!;
        imageBox.Width.Should().BeLessThanOrEqualTo(bodyBox.Width, "an image must not overflow the post column");
        ((double)imageBox.Width / imageBox.Height).Should().BeApproximately((double)Width / Height, 0.02, "the image keeps its proportions");
    }
}
