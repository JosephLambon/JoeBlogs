using FluentAssertions;
using FluentValidation;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Application.Validation;
using Moq;

namespace JoeBlogs.Application.Tests.Validation;

public class PostValidatorTests
{
    private readonly Mock<ITagRepository> _tags = new();

    private CreatePostDtoValidator CreateValidator() => new(_tags.Object);

    private static CreatePostDto Valid() => new() { Title = "Hello", Content = "Body" };

    [Fact]
    public async Task Valid_input_passes_all_rule_sets()
    {
        var result = await CreateValidator().ValidateAsync(Valid(), o => o.IncludeAllRuleSets());

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Title_is_required(string title)
    {
        var dto = Valid();
        dto.Title = title;

        var result = CreateValidator().Validate(dto);

        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreatePostDto.Title));
    }

    [Fact]
    public void Title_longer_than_200_characters_is_rejected()
    {
        var dto = Valid();
        dto.Title = new string('a', 201);

        CreateValidator().Validate(dto).Errors
            .Should().Contain(e => e.PropertyName == nameof(CreatePostDto.Title));
    }

    [Fact]
    public void Title_length_is_measured_after_trimming()
    {
        var dto = Valid();
        dto.Title = "  " + new string('a', 200) + "  ";

        CreateValidator().Validate(dto).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Title_that_produces_an_empty_slug_is_rejected()
    {
        var dto = Valid();
        dto.Title = "!!!";

        CreateValidator().Validate(dto).Errors
            .Should().Contain(e => e.PropertyName == nameof(CreatePostDto.Title)
                                   && e.ErrorMessage.Contains("letter or number"));
    }

    [Fact]
    public void Content_is_required()
    {
        var dto = Valid();
        dto.Content = "";

        CreateValidator().Validate(dto).Errors
            .Should().Contain(e => e.PropertyName == nameof(CreatePostDto.Content));
    }

    [Fact]
    public void Default_rule_set_is_synchronous_and_does_not_touch_the_database()
    {
        // Blazor forms run the default rule set synchronously while the user edits.
        var dto = Valid();
        dto.TagIds = new List<int> { 1, 2 };

        var act = () => CreateValidator().Validate(dto);

        act.Should().NotThrow();
        _tags.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Unknown_tag_ids_are_rejected_by_the_database_rule_set()
    {
        _tags.Setup(t => t.CountExistingAsync(It.IsAny<IReadOnlyCollection<int>>())).ReturnsAsync(1);
        var dto = Valid();
        dto.TagIds = new List<int> { 1, 99 };

        var result = await CreateValidator().ValidateAsync(dto, o => o.IncludeAllRuleSets());

        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(CreatePostDto.TagIds));
    }

    [Fact]
    public async Task Duplicate_tag_ids_are_counted_once()
    {
        _tags.Setup(t => t.CountExistingAsync(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 1))).ReturnsAsync(1);
        var dto = Valid();
        dto.TagIds = new List<int> { 4, 4 };

        var result = await CreateValidator().ValidateAsync(dto, o => o.IncludeAllRuleSets());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task No_tags_does_not_query_the_database()
    {
        await CreateValidator().ValidateAsync(Valid(), o => o.IncludeAllRuleSets());

        _tags.VerifyNoOtherCalls();
    }

    [Fact]
    public void Update_requires_a_positive_id()
    {
        var validator = new UpdatePostDtoValidator(_tags.Object);
        var dto = new UpdatePostDto { Id = 0, Title = "Hello", Content = "Body" };

        validator.Validate(dto).Errors.Should().Contain(e => e.PropertyName == nameof(UpdatePostDto.Id));
    }

    [Fact]
    public void Update_shares_the_create_rules()
    {
        var validator = new UpdatePostDtoValidator(_tags.Object);
        var dto = new UpdatePostDto { Id = 1, Title = "", Content = "" };

        var properties = validator.Validate(dto).Errors.Select(e => e.PropertyName).ToList();

        properties.Should().Contain(new[] { nameof(UpdatePostDto.Title), nameof(UpdatePostDto.Content) });
    }

    [Fact]
    public void Empty_title_reports_one_error()
    {
        var dto = Valid();
        dto.Title = "  ";

        CreateValidator().Validate(dto).Errors.Where(e => e.PropertyName == "Title").Should().ContainSingle();
    }
}
