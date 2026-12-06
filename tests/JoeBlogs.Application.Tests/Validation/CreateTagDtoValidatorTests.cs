using FluentAssertions;
using FluentValidation;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Application.Validation;
using Moq;

namespace JoeBlogs.Application.Tests.Validation;

public class CreateTagDtoValidatorTests
{
    private readonly Mock<ITagRepository> _tags = new();

    private CreateTagDtoValidator CreateValidator() => new(_tags.Object);

    [Theory]
    [InlineData("")]
    [InlineData("    ")]
    public void Name_is_required(string name)
    {
        CreateValidator().Validate(new CreateTagDto { Name = name }).Errors
            .Should().Contain(e => e.PropertyName == nameof(CreateTagDto.Name));
    }

    [Fact]
    public void Name_is_measured_after_trimming()
    {
        var name = "  " + new string('a', 50) + "  ";

        CreateValidator().Validate(new CreateTagDto { Name = name }).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Name_longer_than_50_characters_is_rejected()
    {
        CreateValidator().Validate(new CreateTagDto { Name = new string('a', 51) }).Errors
            .Should().Contain(e => e.PropertyName == nameof(CreateTagDto.Name));
    }

    [Fact]
    public void Name_without_letters_or_numbers_is_rejected()
    {
        CreateValidator().Validate(new CreateTagDto { Name = "!!!" }).Errors
            .Should().Contain(e => e.ErrorMessage.Contains("letter or number"));
    }

    [Fact]
    public void Default_rule_set_does_not_touch_the_database()
    {
        CreateValidator().Validate(new CreateTagDto { Name = "Blazor" });

        _tags.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Name_whose_slug_is_taken_is_rejected_with_a_friendly_message()
    {
        _tags.Setup(t => t.SlugExistsAsync("csharp")).ReturnsAsync(true);

        var result = await CreateValidator()
            .ValidateAsync(new CreateTagDto { Name = " C# " }, o => o.IncludeAllRuleSets());

        result.Errors.Should().ContainSingle(e =>
            e.PropertyName == nameof(CreateTagDto.Name)
            && e.ErrorMessage == "A tag with this name already exists.");
    }

    [Fact]
    public async Task Csharp_and_cplusplus_do_not_clash()
    {
        _tags.Setup(t => t.SlugExistsAsync("csharp")).ReturnsAsync(true);

        var result = await CreateValidator()
            .ValidateAsync(new CreateTagDto { Name = "C++" }, o => o.IncludeAllRuleSets());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Empty_name_reports_one_error()
    {
        CreateValidator().Validate(new CreateTagDto { Name = " " }).Errors.Should().ContainSingle();
    }
}
