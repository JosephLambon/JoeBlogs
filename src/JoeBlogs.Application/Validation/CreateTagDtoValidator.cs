using FluentValidation;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Domain.Rules;

namespace JoeBlogs.Application.Validation;

public sealed class CreateTagDtoValidator : AbstractValidator<CreateTagDto>
{
    public CreateTagDtoValidator(ITagRepository tags)
    {
        RuleFor(x => x.NormalizedName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(TagRules.NameMaxLength)
            .Must(name => Slug.Generate(name).Length > 0).WithMessage("Use at least one letter or number.")
            .OverridePropertyName(nameof(CreateTagDto.Name));

        RuleSet(ValidationRuleSets.Database, () =>
        {
            RuleFor(x => Slug.Generate(x.NormalizedName, TagRules.SlugMaxLength))
                .MustAsync(async (slug, _) => slug.Length == 0 || !await tags.SlugExistsAsync(slug))
                .WithMessage(ValidationMessages.DuplicateTag)
                .OverridePropertyName(nameof(CreateTagDto.Name));
        });
    }
}
