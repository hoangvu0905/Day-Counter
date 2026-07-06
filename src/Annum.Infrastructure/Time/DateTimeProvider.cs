using Annum.Core.Interfaces;

namespace Annum.Infrastructure.Time;

/// <summary>Real system clock. The one place production code reads the wall clock.</summary>
public sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);
}
