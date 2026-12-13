using FluentAssertions;
using JoeBlogs.Web.Site;

namespace JoeBlogs.Web.Tests.Site;

public class DisplayFormatsTests
{
    [Theory]
    [InlineData(1, "st")]
    [InlineData(2, "nd")]
    [InlineData(3, "rd")]
    [InlineData(4, "th")]
    [InlineData(11, "th")]
    [InlineData(12, "th")]
    [InlineData(13, "th")]
    [InlineData(21, "st")]
    [InlineData(22, "nd")]
    [InlineData(23, "rd")]
    [InlineData(30, "th")]
    [InlineData(31, "st")]
    [InlineData(101, "st")]
    [InlineData(111, "th")]
    [InlineData(112, "th")]
    [InlineData(113, "th")]
    public void OrdinalSuffix_follows_English_rules_including_the_teens(int number, string expected)
    {
        DisplayFormats.OrdinalSuffix(number).Should().Be(expected);
    }

    [Fact]
    public void Date_formats_split_around_the_ordinal_suffix()
    {
        var at = new DateTime(2026, 12, 11, 9, 14, 0, DateTimeKind.Utc);

        at.ToString(DisplayFormats.Time).Should().Be("09:14");
        at.ToString(DisplayFormats.DateBeforeSuffix).Should().Be("Friday 11");
        at.ToString(DisplayFormats.DateAfterSuffix).Should().Be("December 2026");
    }
}
