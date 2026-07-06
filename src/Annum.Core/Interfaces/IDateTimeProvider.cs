namespace Annum.Core.Interfaces;

/// <summary>
/// Abstraction over the system clock so date-dependent logic stays deterministic and testable.
/// Implementations live outside Core; tests inject a frozen clock.
/// </summary>
public interface IDateTimeProvider
{
    /// <summary>Current instant in UTC.</summary>
    DateTimeOffset UtcNow { get; }

    /// <summary>Today's calendar date in the app's counting context.</summary>
    DateOnly Today { get; }
}
