using Annum.Core.Interfaces;

namespace Annum.Tests.Fakes;

/// <summary>
/// Deterministic clock for tests. Every date-dependent test injects this so results never
/// depend on the wall clock.
/// </summary>
public sealed class FakeDateTimeProvider : IDateTimeProvider
{
    public FakeDateTimeProvider(DateOnly today) => Today = today;

    public DateOnly Today { get; set; }

    public DateTimeOffset UtcNow => new(Today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
