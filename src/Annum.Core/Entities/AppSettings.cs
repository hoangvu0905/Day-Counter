namespace Annum.Core.Entities;

/// <summary>Per-user (or anonymous) application preferences.</summary>
public class AppSettings
{
    /// <summary>Primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Owner of these settings; null for anonymous/offline usage.</summary>
    public Guid? UserId { get; set; }

    /// <summary>First day of the week used by the calendar grid. Uses the BCL <see cref="DayOfWeek"/>.</summary>
    public DayOfWeek StartOfWeek { get; set; } = DayOfWeek.Monday;

    /// <summary>UI culture, e.g. "en-US" or "vi-VN".</summary>
    public string Language { get; set; } = "vi-VN";
}
