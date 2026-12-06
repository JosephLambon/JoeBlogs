namespace JoeBlogs.Application.Validation;

/// <summary>
/// Rule sets used by the validators. Rules outside any rule set ("default") are
/// synchronous and cheap, so forms can run them as the user edits. Rules that
/// query the database sit in <see cref="Database"/> and run only when a service
/// validates on submit.
/// </summary>
public static class ValidationRuleSets
{
    public const string Database = "Database";
}
