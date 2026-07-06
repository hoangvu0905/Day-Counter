using Annum.Core.Entities;
using Annum.Core.Enums;

namespace Annum.Core.Contracts;

public static class SyncMapping
{
    public static SyncItemDto ToSyncDto(this DayCounterItem c) => new(
        c.Id,
        c.Title,
        c.TargetDate,
        c.ColorHex,
        c.IncludeCurrentDay,
        c.CountDown,
        c.IsHiddenFromCalendar,
        c.StopCountingOnEncounter,
        c.IsPrimary,
        c.LastModifiedUtc,
        c.SyncStatus);

    /// <summary>
    /// Copies the DTO's mutable fields onto an entity. Ownership (UserId) and primary
    /// reconciliation are handled by the server, not here.
    /// </summary>
    public static void ApplyTo(this SyncItemDto dto, DayCounterItem entity)
    {
        entity.Title = dto.Title;
        entity.TargetDate = dto.TargetDate;
        entity.ColorHex = dto.ColorHex;
        entity.IncludeCurrentDay = dto.IncludeCurrentDay;
        entity.CountDown = dto.CountDown;
        entity.IsHiddenFromCalendar = dto.IsHiddenFromCalendar;
        entity.StopCountingOnEncounter = dto.StopCountingOnEncounter;
        entity.IsPrimary = dto.IsPrimary;
        entity.LastModifiedUtc = dto.LastModifiedUtc;
        entity.SyncStatus = SyncStatus.Synced;
    }
}
