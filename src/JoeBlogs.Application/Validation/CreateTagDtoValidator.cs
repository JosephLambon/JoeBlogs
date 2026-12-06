using FluentValidation;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Domain.Rules;

namespace JoeBlogs.Application.Validation;

public sealed class CreateTagDtoValidator : AbstractValidator<CreateTagDto>
{
    public CreateTagDtoValidator(ITagRepository tags)
    {
        // The service trims the name before saving, so validate the trimmed value.
        RuleFor(x => Trimmed(x.Name))
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(TagRules.NameMaxLength)
            .Must(name => Slug.Generate(name).Length > 0).WithMessage("Use at least one letter or number.")
            .OverridePropertyName(nameof(CreateTagDto.Name));

        RuleSet(ValidationRuleSets.Database, () =>
        {
            RuleFor(x => SlugFor(x.Name))
                .MustAsync(async (slug, _) => slug.Length == 0 || !await tags.SlugExistsAsync(slug))
                .WithMessage("A tag with this name already exists.")
                .OverridePropertyName(nameof(CreateTagDto.Name));
        });
    }

    private static string Trimmed(string? name) => (name ?? string.Empty).Trim();

    private static string SlugFor(string? name) => Slug.Generate(Trimmed(name), TagRules.SlugMaxLength);
}
