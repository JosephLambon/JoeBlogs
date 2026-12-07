using Microsoft.Extensions.Configuration;

namespace JoeBlogs.E2E.Tests.Infrastructure;

/// <summary>
/// A configuration source for the app's <c>Features:*</c> flags that tests can flip while
/// the app runs. Setting a flag reloads configuration, so <c>IOptionsMonitor</c> readers
/// see it on their next read, the same way an App Service setting change would land.
/// </summary>
public sealed class TestFeatureFlags : ConfigurationProvider, IConfigurationSource
{
    public IConfigurationProvider Build(IConfigurationBuilder builder) => this;

    // Each change swaps in a new dictionary rather than editing the one the app may be reading.
    public void Set(string flag, bool enabled) =>
        Replace(data => data[$"Features:{flag}"] = enabled ? "true" : "false");

    /// <summary>Turns every flag a test set back off.</summary>
    public void Reset() => Replace(data =>
    {
        foreach (var key in data.Keys.ToList())
        {
            data[key] = "false";
        }
    });

    private void Replace(Action<IDictionary<string, string?>> change)
    {
        var next = new Dictionary<string, string?>(Data, StringComparer.OrdinalIgnoreCase);
        change(next);
        Data = next;
        OnReload();
    }
}
