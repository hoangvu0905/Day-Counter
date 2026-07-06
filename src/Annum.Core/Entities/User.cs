using Annum.Core.Enums;

namespace Annum.Core.Entities;

/// <summary>
/// An authenticated account. Anonymous/offline usage does not require a User;
/// in that case <see cref="DayCounterItem.UserId"/> is null.
/// </summary>
public class User
{
    /// <summary>Client-generated primary key (stable across offline → server sync).</summary>
    public Guid Id { get; set; }

    /// <summary>Login email.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>PBKDF2 password hash for local accounts; null for external-only accounts.</summary>
    public string? PasswordHash { get; set; }

    /// <summary>How this user authenticates.</summary>
    public AuthProvider AuthProvider { get; set; } = AuthProvider.Local;

    /// <summary>Stable identifier from the external provider (Google/Facebook), when applicable.</summary>
    public string? ExternalId { get; set; }

    /// <summary>Optional display name (from the external provider or user profile).</summary>
    public string? DisplayName { get; set; }

    /// <summary>Creation timestamp in UTC.</summary>
    public DateTime CreatedAt { get; set; }
}
