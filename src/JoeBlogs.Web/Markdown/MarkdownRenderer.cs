using Markdig;

namespace JoeBlogs.Web.Markdown;

public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .Build();

    public static string Render(string source)
    {
        if (string.IsNullOrEmpty(source))
        {
            return string.Empty;
        }

        return Markdig.Markdown.ToHtml(source, Pipeline);
    }
}
