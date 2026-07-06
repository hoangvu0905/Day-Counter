using Annum.Core.Enums;

namespace Annum.Core.Contracts;

/// <summary>
/// Wire representation of a counter for synchronization. Carries the counter's fields plus the
/// sync metadata (<see cref="LastModifiedUtc"/>, <see cref="SyncStatus"/>). UserId is intentionally
/// omitted — the server always scopes rows to the authenticated user.
/// </summary>
public sealed record SyncItemDto(
    Guid Id,
    string Title,
    DateTime TargetDate,
    string ColorHex,
    bool IncludeCurrentDay,
    bool CountDown,
    bool IsHiddenFromCalendar,
    bool StopCountingOnEncounter,
    bool IsPrimary,
    DateTime LastModifiedUtc,
    SyncStatus SyncStatus);

/// <summary>A batch of local changes pushed to the server (creates/updates/deletes).</summary>
public sealed record SyncPushRequest(IReadOnlyList<SyncItemDto> Changes);

/// <summary>The server's authoritative items (optionally filtered by "changed since") plus server time.</summary>
public sealed record SyncPullResponse(IReadOnlyList<SyncItemDto> Items, DateTime ServerTimeUtc);
