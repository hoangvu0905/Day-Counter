namespace Annum.Core.Enums;

/// <summary>Identity provider used to authenticate a <see cref="Entities.User"/>.</summary>
public enum AuthProvider
{
    Local = 0,
    Google = 1,
    Facebook = 2
}

/// <summary>
/// Offline synchronization state of a record on a client device.
/// The sync engine (Part 8) uses this to decide what to push to the server.
/// </summary>
public enum SyncStatus
{
    Synced = 0,
    PendingCreate = 1,
    PendingUpdate = 2,
    PendingDelete = 3
}

/// <summary>Direction of a day count relative to today.</summary>
public enum CountDirection
{
    /// <summary>The target date is in the past (days have passed).</summary>
    Passed,

    /// <summary>The target date is in the future (days remaining).</summary>
    Remaining,

    /// <summary>The target date is today.</summary>
    Today
}
