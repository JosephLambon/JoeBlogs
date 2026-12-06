using FluentAssertions;
using JoeBlogs.Domain.Rules;

namespace JoeBlogs.Domain.Tests.Rules;

public class SlugTests
{
    [Theory]
    [InlineData("Hello World", "hello-world")]
    [InlineData("My First Blog Post!", "my-first-blog-post")]
    [InlineData("  Leading Spaces  ", "leading-spaces")]
    [InlineData("Multiple   Spaces", "multiple-spaces")]
    [InlineData("Special---Chars", "special-chars")]
    [InlineData("Entity Framework", "entity-framework")]
    [InlineData(".NET Core", "net-core")]
    [InlineData("ASP.NET", "aspnet")]
    [InlineData("Café au lait", "cafe-au-lait")]
    public void Generate_produces_url_friendly_slug(string input, string expected)
    {
        Slug.Generate(input).Should().Be(expected);
    }

    [Theory]
    [InlineData("C#", "csharp")]
    [InlineData("F#", "fsharp")]
    [InlineData("C++", "cplusplus")]
    [InlineData("C# Tips & Tricks", "csharp-tips-tricks")]
    public void Generate_spells_out_sharp_and_plus_so_languages_do_not_collide(string input, string expected)
    {
        Slug.Generate(input).Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!!!")]
    [InlineData("—")]
    public void Generate_returns_empty_when_there_is_nothing_url_friendly(string input)
    {
        Slug.Generate(input).Should().BeEmpty();
    }

    [Fact]
    public void Generate_cuts_to_max_length_without_trailing_hyphen()
    {
        Slug.Generate("aaaa bbbb", maxLength: 5).Should().Be("aaaa");
    }

    [Fact]
    public void WithSuffix_appends_number()
    {
        Slug.WithSuffix("hello-world", 2, maxLength: 200).Should().Be("hello-world-2");
    }

    [Fact]
    public void WithSuffix_trims_base_so_result_fits_max_length()
    {
        var baseSlug = new string('a', 198) + "-b";

        var result = Slug.WithSuffix(baseSlug, 12, maxLength: 200);

        result.Length.Should().BeLessThanOrEqualTo(200);
        result.Should().EndWith("-12");
        result.Should().NotContain("--");
    }
}
