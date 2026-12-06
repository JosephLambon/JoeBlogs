using FluentAssertions;
using JoeBlogs.Domain.Rules;

namespace JoeBlogs.Domain.Tests.Rules;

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

    [Fact]
    public void Generate_defaults_to_the_long_post_threshold()
    {
        var content = new string('a', PostRules.LongPostThreshold + 1);

        Excerpt.Generate(content, displayInFull: false).IsTruncated.Should().BeTrue();
        Excerpt.Generate(content[..PostRules.LongPostThreshold], displayInFull: false).IsTruncated.Should().BeFalse();
    }

    [Theory]
    [InlineData("If x < 5 we stop. ")]
    [InlineData("Use a -> b and x < y; ")]
    public void Generate_does_not_treat_a_bare_less_than_as_a_tag(string prefix)
    {
        var content = prefix + string.Join(' ', Enumerable.Repeat("word", 700));

        var result = Excerpt.Generate(content, displayInFull: false, maxChars: 2000);

        result.IsTruncated.Should().BeTrue();
        result.DisplayContent.Length.Should().BeGreaterThan(1900);
    }

    [Theory]
    [InlineData("Compare with `a<b` in code. ")]
    [InlineData("Loop while i<n holds. ")]
    public void Generate_does_not_treat_less_than_before_a_letter_as_a_tag_when_no_tag_follows(string prefix)
    {
        var content = prefix + string.Join(' ', Enumerable.Repeat("word", 700));

        var result = Excerpt.Generate(content, displayInFull: false, maxChars: 2000);

        result.DisplayContent.Length.Should().BeGreaterThan(1900);
    }

    [Fact]
    public void Generate_backs_off_before_a_comment_left_open_at_the_cut()
    {
        var content = "Start <!-- a > b " + string.Join(' ', Enumerable.Repeat("word", 700)) + " -->";

        var result = Excerpt.Generate(content, displayInFull: false, maxChars: 2000);

        result.DisplayContent.Should().NotContain("<!--");
    }

    [Fact]
    public void Generate_still_backs_off_before_a_real_tag_cut_in_half()
    {
        var content = new string('a', 1990) + " <a href=\"https://example.com/long\">x</a>";

        var result = Excerpt.Generate(content, displayInFull: false, maxChars: 2000);

        result.DisplayContent.Should().NotContain("<a");
    }
}
