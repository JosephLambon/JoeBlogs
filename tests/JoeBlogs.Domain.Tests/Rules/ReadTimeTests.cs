using FluentAssertions;
using JoeBlogs.Domain.Rules;

namespace JoeBlogs.Domain.Tests.Rules;

public class ReadTimeTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("just a few words")]
    public void Minutes_is_at_least_one(string content)
    {
        ReadTime.Minutes(content).Should().Be(1);
    }

    [Fact]
    public void Minutes_is_word_count_over_two_hundred()
    {
        var content = string.Join(' ', Enumerable.Repeat("word", 1000));

        ReadTime.Minutes(content).Should().Be(5);
    }
}
