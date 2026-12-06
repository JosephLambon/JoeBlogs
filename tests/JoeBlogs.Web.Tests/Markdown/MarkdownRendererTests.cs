using FluentAssertions;
using JoeBlogs.Web.Markdown;

namespace JoeBlogs.Web.Tests.Markdown;

public class MarkdownRendererTests
{
    [Fact]
    public void Render_returns_empty_for_empty_source()
    {
        MarkdownRenderer.Render(string.Empty).Should().BeEmpty();
    }

    [Fact]
    public void Render_converts_basic_markdown()
    {
        var html = MarkdownRenderer.Render("**bold** and *italic*");

        html.Should().Contain("<strong>bold</strong>");
        html.Should().Contain("<em>italic</em>");
    }

    [Fact]
    public void Render_strips_script_elements()
    {
        var html = MarkdownRenderer.Render("Hi\n\n<script>alert('x')</script>");

        html.Should().NotContainEquivalentOf("<script");
        html.Should().NotContain("alert(");
    }

    [Fact]
    public void Render_strips_event_handler_attributes()
    {
        var html = MarkdownRenderer.Render("<img src=\"https://example.com/a.png\" onerror=\"alert(1)\">");

        html.Should().NotContainEquivalentOf("onerror");
        html.Should().Contain("<img");
    }

    [Fact]
    public void Render_strips_javascript_urls_from_links()
    {
        var html = MarkdownRenderer.Render("[click](javascript:alert(1))");

        html.Should().NotContainEquivalentOf("javascript:");
    }

    [Theory]
    [InlineData("https://www.youtube.com/embed/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ")]
    public void Render_keeps_youtube_embed_iframes(string src)
    {
        var html = MarkdownRenderer.Render(
            $"<iframe width=\"560\" height=\"315\" src=\"{src}\" title=\"Video\" frameborder=\"0\" allowfullscreen></iframe>");

        html.Should().Contain("<iframe");
        html.Should().Contain(src);
    }

    [Theory]
    [InlineData("https://evil.example.com/embed/x")]
    [InlineData("http://www.youtube.com/embed/x")]
    [InlineData("https://www.youtube.com.evil.example/embed/x")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://www.youtube.com/watch?v=x")]
    public void Render_removes_iframes_not_pointing_at_a_youtube_embed(string src)
    {
        var html = MarkdownRenderer.Render($"<iframe src=\"{src}\"></iframe>");

        html.Should().NotContainEquivalentOf("<iframe");
    }

    [Fact]
    public void Render_removes_iframe_with_no_src()
    {
        var html = MarkdownRenderer.Render("<iframe srcdoc=\"<script>alert(1)</script>\"></iframe>");

        html.Should().NotContainEquivalentOf("<iframe");
        html.Should().NotContainEquivalentOf("srcdoc");
    }

    [Fact]
    public void Render_keeps_heading_ids_and_code_language_classes()
    {
        var html = MarkdownRenderer.Render("## Why Blazor?\n\n```csharp\nvar x = 1;\n```");

        html.Should().Contain("id=\"why-blazor\"");
        html.Should().Contain("class=\"language-csharp\"");
    }

    [Fact]
    public void Render_keeps_tables()
    {
        var html = MarkdownRenderer.Render("| a | b |\n|---|---|\n| 1 | 2 |");

        html.Should().Contain("<table");
        html.Should().Contain("<td>1</td>");
    }

    [Fact]
    public void Render_closes_elements_left_open_by_a_truncated_excerpt()
    {
        var html = MarkdownRenderer.Render("text before\n\n<div>unclosed block");

        html.Should().Contain("</div>");
    }
}
