namespace JoeBlogs.E2E.Tests.Infrastructure;

/// <summary>
/// The app's clock, set by the tests so publish times (and therefore day grouping
/// and ordering) are deterministic. Unlike <c>FakeTimeProvider</c> it can be reset
/// to an earlier time between tests.
/// </summary>
public sealed class TestClock(DateTimeOffset start) : TimeProvider
{
    private long _utcTicks = start.UtcTicks;

    public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _utcTicks), TimeSpan.Zero);

    public void Set(DateTimeOffset utcNow) => Interlocked.Exchange(ref _utcTicks, utcNow.UtcTicks);

    public void Advance(TimeSpan by) => Interlocked.Add(ref _utcTicks, by.Ticks);
}
