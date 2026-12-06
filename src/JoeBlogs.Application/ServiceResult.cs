namespace JoeBlogs.Application;

/// <summary>
/// Outcome of a write operation: success with a value, validation failure with
/// errors keyed by input property name, or "not found".
/// </summary>
public sealed class ServiceResult<T> where T : class
{
    private static readonly IReadOnlyDictionary<string, string[]> NoErrors =
        new Dictionary<string, string[]>();

    private ServiceResult(T? value, IReadOnlyDictionary<string, string[]> errors, bool isNotFound)
    {
        Value = value;
        Errors = errors;
        IsNotFound = isNotFound;
    }

    public T? Value { get; }
    public IReadOnlyDictionary<string, string[]> Errors { get; }
    public bool IsNotFound { get; }
    public bool Succeeded => Value is not null;

    public static ServiceResult<T> Success(T value) => new(value, NoErrors, false);

    public static ServiceResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors) => new(null, errors, false);

    public static ServiceResult<T> NotFound() => new(null, NoErrors, true);
}
