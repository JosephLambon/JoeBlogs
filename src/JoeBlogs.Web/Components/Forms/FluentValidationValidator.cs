using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace JoeBlogs.Web.Components.Forms;

/// <summary>
/// Bridges FluentValidation into a Blazor <see cref="EditForm"/>: drop it inside
/// the form in place of <c>DataAnnotationsValidator</c>. It resolves
/// <c>IValidator&lt;TModel&gt;</c> from DI for the form's model and runs the
/// validator's default rule set, which is synchronous by convention, on field
/// changes and on submit. Rules that need the database live in the
/// "Database" rule set and run in the service on save; pass the errors the
/// service returns through <see cref="ServerErrors"/> to show them inline.
/// </summary>
public sealed class FluentValidationValidator : ComponentBase, IDisposable
{
    private EditContext? _editContext;
    private ValidationMessageStore? _messages;
    private IValidator? _validator;
    private IReadOnlyDictionary<string, string[]>? _shownServerErrors;

    [CascadingParameter] private EditContext? CurrentEditContext { get; set; }

    [Inject] private IServiceProvider Services { get; set; } = default!;

    /// <summary>Errors returned by the service on save, keyed by model property name.</summary>
    [Parameter] public IReadOnlyDictionary<string, string[]>? ServerErrors { get; set; }

    protected override void OnParametersSet()
    {
        if (CurrentEditContext is null)
        {
            throw new InvalidOperationException(
                $"{nameof(FluentValidationValidator)} must be placed inside an {nameof(EditForm)}.");
        }

        if (!ReferenceEquals(CurrentEditContext, _editContext))
        {
            Detach();
            _editContext = CurrentEditContext;
            _messages = new ValidationMessageStore(_editContext);
            _validator = ResolveValidator(_editContext.Model.GetType());
            _editContext.OnValidationRequested += OnValidationRequested;
            _editContext.OnFieldChanged += OnFieldChanged;
            _shownServerErrors = null;
        }

        if (!ReferenceEquals(ServerErrors, _shownServerErrors))
        {
            _shownServerErrors = ServerErrors;
            ShowServerErrors();
        }
    }

    private IValidator ResolveValidator(Type modelType)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(modelType);
        return Services.GetService(validatorType) as IValidator
            ?? throw new InvalidOperationException($"No IValidator<{modelType.Name}> is registered.");
    }

    private void OnValidationRequested(object? sender, ValidationRequestedEventArgs e)
    {
        var model = _editContext!.Model;
        _messages!.Clear();

        var result = _validator!.Validate(new ValidationContext<object>(model));
        foreach (var error in result.Errors)
        {
            _messages.Add(_editContext.Field(error.PropertyName), error.ErrorMessage);
        }

        _editContext.NotifyValidationStateChanged();
    }

    private void OnFieldChanged(object? sender, FieldChangedEventArgs e)
    {
        var field = e.FieldIdentifier;
        if (!ReferenceEquals(field.Model, _editContext!.Model))
        {
            return;
        }

        _messages!.Clear(field);

        // Validate the whole model with the default rule set and keep only this
        // field's errors. (IncludeProperties would bypass rule sets and run the
        // async "Database" rules too.)
        var result = _validator!.Validate(new ValidationContext<object>(field.Model));
        foreach (var error in result.Errors.Where(err => err.PropertyName == field.FieldName))
        {
            _messages.Add(field, error.ErrorMessage);
        }

        _editContext.NotifyValidationStateChanged();
    }

    private void ShowServerErrors()
    {
        if (_editContext is null || _messages is null)
        {
            return;
        }

        _messages.Clear();
        if (ServerErrors is not null)
        {
            foreach (var (property, errors) in ServerErrors)
            {
                _messages.Add(_editContext.Field(property), errors);
            }
        }

        _editContext.NotifyValidationStateChanged();
    }

    private void Detach()
    {
        if (_editContext is null)
        {
            return;
        }

        _editContext.OnValidationRequested -= OnValidationRequested;
        _editContext.OnFieldChanged -= OnFieldChanged;
        _messages?.Clear();
        _editContext.NotifyValidationStateChanged();
    }

    public void Dispose() => Detach();
}
