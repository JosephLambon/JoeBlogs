using FluentAssertions;
using JoeBlogs.Core.Services;

namespace JoeBlogs.Core.Tests.Services.Helpers;

public class ExcerptTests
{
    [Fact]
    public void Generate_returns_full_content_when_under_limit()
    {
        var content = new string('a', 1500);

        var result = Excerpt.Generate(content, displayInFull: false);

        result.DisplayContent.Should().Be(content);
        result.IsTruncated.Should().BeFalse();
    }

    [Fact]
    public void Generate_returns_full_content_when_at_limit()
    {
        var content = new string('a', 2000);

        var result = Excerpt.Generate(content, displayInFull: false);

        result.DisplayContent.Should().Be(content);
        result.IsTruncated.Should().BeFalse();
    }

    [Fact]
    public void Generate_truncates_at_last_whitespace_with_ellipsis_when_over_limit()
    {
        var prefix = new string('a', 1995);
        var content = prefix + " word_after_boundary_padding_padding_padding";

        var result = Excerpt.Generate(content, displayInFull: false, maxChars: 2000);

        result.IsTruncated.Should().BeTrue();
        result.DisplayContent.Should().EndWith(" …");
        result.DisplayContent.Should().NotContain("word_after_boundary");
        result.DisplayContent.Length.Should().BeLessThanOrEqualTo(2000 + 2);
    }

    [Fact]
    public void Generate_returns_full_content_when_DisplayInFull_is_true_regardless_of_length()
    {
        var content = new string('a', 5000);

        var result = Excerpt.Generate(content, displayInFull: true);

        result.DisplayContent.Should().Be(content);
        result.IsTruncated.Should().BeFalse();
    }

    [Fact]
    public void Generate_hard_cuts_at_max_chars_when_no_whitespace_present()
    {
        var content = new string('a', 5000);

        var result = Excerpt.Generate(content, displayInFull: false, maxChars: 2000);

        result.IsTruncated.Should().BeTrue();
        result.DisplayContent.Should().EndWith(" …");
        result.DisplayContent.Should().StartWith(new string('a', 2000));
    }

    [Fact]
    public void Generate_returns_empty_for_empty_content()
    {
        var result = Excerpt.Generate(string.Empty, displayInFull: false);

        result.DisplayContent.Should().Be(string.Empty);
        result.IsTruncated.Should().BeFalse();
    }

    [Fact]
    public void Generate_backs_off_when_cut_falls_inside_html_tag()
    {
        var prefix = new string('a', 1900) + " ";
        var openIframe = "<iframe width=\"315\" height=\"560\" src=\"https://www.youtube.com/embed/XYZ\" frameborder=\"0\" allowfullscreen>";
        var content = prefix + openIframe + "video</iframe> more content after the iframe close tag";

        var result = Excerpt.Generate(content, displayInFull: false, maxChars: 2000);

        result.IsTruncated.Should().BeTrue();
        result.DisplayContent.Should().NotContain("<iframe");
        result.DisplayContent.Should().EndWith(" …");
    }

    [Fact]
    public void Generate_backs_off_before_unclosed_block_tag_straddling_boundary()
    {
        var content =
            new string('a', 1800) + " <div>"
            + new string('b', 100) + " "
            + new string('c', 100)
            + " </div> trailing content after the closing div tag";

        var result = Excerpt.Generate(content, displayInFull: false, maxChars: 2000);

        result.IsTruncated.Should().BeTrue();
        result.DisplayContent.Should().NotContain("<div");
        result.DisplayContent.Should().EndWith(" …");
    }

    [Fact]
    public void Generate_preserves_fully_closed_tag_pair_within_prefix()
    {
        var openClose = "<iframe src=\"https://example.com\"></iframe> ";
        var content = openClose + new string('a', 3000);

        var result = Excerpt.Generate(content, displayInFull: false, maxChars: 2000);

        result.IsTruncated.Should().BeTrue();
        result.DisplayContent.Should().Contain("<iframe");
        result.DisplayContent.Should().Contain("</iframe>");
        result.DisplayContent.Should().EndWith(" …");
    }

    [Fact]
    public void Generate_treats_void_elements_as_self_closed()
    {
        var content = new string('a', 1900) + " <br/> " + new string('b', 200);

        var result = Excerpt.Generate(content, displayInFull: false, maxChars: 2000);

        result.IsTruncated.Should().BeTrue();
        result.DisplayContent.Should().Contain("<br/>");
        result.DisplayContent.Should().EndWith(" …");
    }
}
