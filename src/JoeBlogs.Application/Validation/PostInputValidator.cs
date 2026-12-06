using FluentValidation;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Domain.Rules;

namespace JoeBlogs.Application.Validation;

/// <summary>Rules shared by <see cref="CreatePostDto"/> and <see cref="UpdatePostDto"/>.</summary>
public abstract class PostInputValidator<T> : AbstractValidator<T> where T : PostInputDto
{
    protected PostInputValidator(ITagRepository tags)
    {
        // The service saves the trimmed title, so validate the trimmed value.
        RuleFor(x => (x.Title ?? string.Empty).Trim())
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(PostRules.TitleMaxLength)
            .Must(title => Slug.Generate(title).Length > 0)
                .WithMessage("Title must contain at least one letter or number.")
            .OverridePropertyName(nameof(PostInputDto.Title));

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content is required.");

        RuleFor(x => x.TagIds)
            .NotNull();

        RuleSet(ValidationRuleSets.Database, () =>
        {
            RuleFor(x => x.TagIds)
                .MustAsync(async (ids, _) =>
                {
                    var distinct = (ids ?? new List<int>()).Distinct().ToList();
                    return distinct.Count == 0 || await tags.CountExistingAsync(distinct) == distinct.Count;
                })
                .WithMessage("One or more selected tags no longer exist. Reload the page and try again.");
        });
    }
}

public sealed class CreatePostDtoValidator : PostInputValidator<CreatePostDto>
{
    public CreatePostDtoValidator(ITagRepository tags) : base(tags)
    {
    }
}

public sealed class UpdatePostDtoValidator : PostInputValidator<UpdatePostDto>
{
    public UpdatePostDtoValidator(ITagRepository tags) : base(tags)
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
