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

    [Fact]
    public void Render_strips_form_controls_that_could_phish_credentials()
    {
        var html = MarkdownRenderer.Render(
            "<form action=\"https://evil.example\" method=\"post\"><input type=\"password\" name=\"p\"><button>Go</button><textarea></textarea><select><option>x</option></select></form>");

        html.Should().NotContainEquivalentOf("<form");
        html.Should().NotContainEquivalentOf("<button");
        html.Should().NotContainEquivalentOf("<textarea");
        html.Should().NotContainEquivalentOf("<select");
        html.Should().NotContainEquivalentOf("type=\"password\"");
    }

    [Fact]
    public void Render_keeps_task_list_checkboxes_disabled()
    {
        var html = MarkdownRenderer.Render("- [x] done\n- [ ] todo");

        html.Should().Contain("type=\"checkbox\"");
        html.Should().Contain("disabled");
    }

    [Fact]
    public void Render_strips_inline_styles()
    {
        var html = MarkdownRenderer.Render(
            "<p style=\"position:fixed;top:0;z-index:9999;background:url(https://evil.example/t.png)\">x</p>");

        html.Should().NotContainEquivalentOf("style=");
        html.Should().NotContain("evil.example");
    }

    [Fact]
    public void Render_drops_ids_from_raw_html_so_posts_cannot_clobber_page_elements()
    {
        var html = MarkdownRenderer.Render("<div id=\"blazor-error-ui\">x</div>\n\n<span id=\"top\">y</span>");

        html.Should().NotContain("blazor-error-ui");
        html.Should().NotContain("id=\"top\"");
    }

    [Fact]
    public void Render_keeps_only_markdown_generated_classes()
    {
        var html = MarkdownRenderer.Render("<div class=\"jb-admin-error jb-post\">x</div>\n\n```js\nx\n```");

        html.Should().NotContain("jb-admin-error");
        html.Should().Contain("language-js");
    }

    [Fact]
    public void Render_limits_iframe_permissions_to_a_safe_list()
    {
        var html = MarkdownRenderer.Render(
            "<iframe src=\"https://www.youtube.com/embed/x\" allow=\"camera; microphone; geolocation; autoplay; encrypted-media\" allowfullscreen></iframe>");

        html.Should().Contain("<iframe");
        html.Should().NotContain("camera").And.NotContain("microphone").And.NotContain("geolocation");
        html.Should().Contain("autoplay").And.Contain("encrypted-media");
    }

    [Fact]
    public void Render_drops_iframe_only_attributes_from_other_elements()
    {
        var html = MarkdownRenderer.Render("<div allow=\"camera\" allowfullscreen frameborder=\"0\">x</div>");

        html.Should().NotContain("allow").And.NotContain("frameborder");
    }

    [Theory]
    [InlineData("Email <joe@example.com>", "href=\"mailto:joe@example.com\"")]
    [InlineData("[mail](mailto:joe@example.com)", "href=\"mailto:joe@example.com\"")]
    [InlineData("[call](tel:+441234567890)", "href=\"tel:+441234567890\"")]
    public void Render_keeps_mailto_and_tel_links(string markdown, string expected)
    {
        MarkdownRenderer.Render(markdown).Should().Contain(expected);
    }

    [Fact]
    public void Render_keeps_footnote_anchor_ids()
    {
        var html = MarkdownRenderer.Render("Text[^1].\n\n[^1]: The note.");

        html.Should().Contain("id=\"fnref:1\"");
        html.Should().Contain("id=\"fn:1\"");
    }

    [Fact]
    public void Render_still_drops_footnote_style_ids_written_as_raw_html_on_other_elements()
    {
        MarkdownRenderer.Render("<div id=\"fn:1\">x</div>").Should().NotContain("id=");
    }

    [Theory]
    [InlineData("![clip](https://example.com/clip.mp4)", "<video")]
    [InlineData("![song](https://example.com/song.mp3)", "<audio")]
    public void Render_keeps_markdown_media_links(string markdown, string element)
    {
        var html = MarkdownRenderer.Render(markdown);

        html.Should().Contain(element);
        html.Should().Contain("src=\"https://example.com/");
    }

    [Fact]
    public void Render_keeps_table_column_alignment_but_no_other_inline_style()
    {
        var html = MarkdownRenderer.Render("| a | b |\n|--:|:-:|\n| 1 | 2 |");

        html.Should().Contain("text-align: right");
        html.Should().Contain("text-align: center");
    }

    [Fact]
    public void Render_keeps_lazy_loading_on_images()
    {
        MarkdownRenderer.Render("<img src=\"https://example.com/x.png\" loading=\"lazy\">")
            .Should().Contain("loading=\"lazy\"");
    }

    [Fact]
    public void Render_keeps_only_text_align_in_table_cell_styles()
    {
        var html = MarkdownRenderer.Render(
            "<table><tr><td style=\"text-align: right; position: fixed; background: url(https://evil.example/t.png)\">x</td></tr></table>");

        html.Should().NotContain("position").And.NotContain("evil.example");
    }

    [Fact]
    public void Render_strips_script_urls_from_media_sources()
    {
        var html = MarkdownRenderer.Render(
            "<video controls src=\"javascript:alert(1)\"><source src=\"javascript:alert(2)\"></video>");

        html.Should().NotContainEquivalentOf("javascript:");
    }
}
