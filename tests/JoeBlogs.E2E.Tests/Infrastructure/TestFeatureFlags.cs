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

    public void Set(string flag, bool enabled)
    {
        Data[$"Features:{flag}"] = enabled ? "true" : "false";
        OnReload();
    }

    /// <summary>Turns every flag a test set back off.</summary>
    public void Reset()
    {
        foreach (var key in Data.Keys.ToList())
        {
            Data[key] = "false";
        }
        OnReload();
    }
}
