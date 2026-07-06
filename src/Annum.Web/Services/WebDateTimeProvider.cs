using Annum.Core.Interfaces;

namespace Annum.Web.Services;

/// <summary>Browser clock. "Today" uses the user's local date (personal counters are local).</summary>
public sealed class WebDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
}
