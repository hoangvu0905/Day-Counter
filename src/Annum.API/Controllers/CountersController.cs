using Annum.API.Contracts;
using Annum.API.Extensions;
using Annum.Core.Common;
using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Annum.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class CountersController : ControllerBase
{
    private readonly IDayCounterRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;

    public CountersController(IDayCounterRepository repo, IUnitOfWork uow, IDateTimeProvider clock)
    {
        _repo = repo;
        _uow = uow;
        _clock = clock;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DayCounterDto>>> GetAll(CancellationToken cancellationToken)
    {
        var counters = await _repo.GetByUserAsync(User.GetUserId(), cancellationToken);
        return Ok(counters.Select(c => c.ToDto()).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DayCounterDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var counter = await _repo.GetByIdAsync(id, cancellationToken);
        if (counter is null || counter.UserId != User.GetUserId())
        {
            return NotFound();
        }

        return Ok(counter.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<DayCounterDto>> Create(DayCounterDto dto, CancellationToken cancellationToken)
    {
        if (Validate(dto) is { } validationError)
        {
            return validationError;
        }

        var userId = User.GetUserId();
        var now = _clock.UtcNow.UtcDateTime;
        var existing = await _repo.GetByUserAsync(userId, cancellationToken);

        // The very first counter for a user is automatically primary.
        bool isPrimary = existing.Count == 0 || dto.IsPrimary;

        // Demote current primaries first (separate save) so the single-primary filtered unique
        // index is never transiently violated within one transaction.
        if (isPrimary)
        {
            await DemotePrimariesAsync(existing, keepId: Guid.Empty, now, cancellationToken);
        }

        var counter = new DayCounterItem
        {
            Id = dto.Id == Guid.Empty ? Guid.NewGuid() : dto.Id,
            UserId = userId,
            Title = dto.Title,
            TargetDate = dto.TargetDate,
            ColorHex = ColorHex.Normalize(dto.ColorHex),
            IncludeCurrentDay = dto.IncludeCurrentDay,
            CountDown = dto.CountDown,
            IsHiddenFromCalendar = dto.IsHiddenFromCalendar,
            StopCountingOnEncounter = dto.StopCountingOnEncounter,
            IsPrimary = isPrimary,
            LastModifiedUtc = now,
            SyncStatus = SyncStatus.Synced,
        };

        await _repo.AddAsync(counter, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = counter.Id }, counter.ToDto());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DayCounterDto>> Update(Guid id, DayCounterDto dto, CancellationToken cancellationToken)
    {
        if (Validate(dto) is { } validationError)
        {
            return validationError;
        }

        var userId = User.GetUserId();
        var counter = await _repo.GetByIdAsync(id, cancellationToken);
        if (counter is null || counter.UserId != userId)
        {
            return NotFound();
        }

        var now = _clock.UtcNow.UtcDateTime;

        // Becoming primary: demote the others first (separate save) to keep exactly one primary.
        if (dto.IsPrimary && !counter.IsPrimary)
        {
            var all = await _repo.GetByUserAsync(userId, cancellationToken);
            await DemotePrimariesAsync(all, keepId: counter.Id, now, cancellationToken);
        }

        counter.Title = dto.Title;
        counter.TargetDate = dto.TargetDate;
        counter.ColorHex = ColorHex.Normalize(dto.ColorHex);
        counter.IncludeCurrentDay = dto.IncludeCurrentDay;
        counter.CountDown = dto.CountDown;
        counter.IsHiddenFromCalendar = dto.IsHiddenFromCalendar;
        counter.StopCountingOnEncounter = dto.StopCountingOnEncounter;
        counter.IsPrimary = dto.IsPrimary;
        counter.LastModifiedUtc = now;

        _repo.Update(counter);
        await _uow.SaveChangesAsync(cancellationToken);

        return Ok(counter.ToDto());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var counter = await _repo.GetByIdAsync(id, cancellationToken);
        if (counter is null || counter.UserId != User.GetUserId())
        {
            return NotFound();
        }

        _repo.Remove(counter);
        await _uow.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task DemotePrimariesAsync(IReadOnlyList<DayCounterItem> counters, Guid keepId, DateTime now, CancellationToken cancellationToken)
    {
        var demotedAny = false;
        foreach (var c in counters.Where(c => c.IsPrimary && c.Id != keepId))
        {
            c.IsPrimary = false;
            c.LastModifiedUtc = now;
            _repo.Update(c);
            demotedAny = true;
        }

        if (demotedAny)
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }
    }

    private ActionResult? Validate(DayCounterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
        {
            return BadRequest("Title is required.");
        }

        if (!ColorHex.IsValid(dto.ColorHex))
        {
            return BadRequest("ColorHex must be a #RRGGBB value.");
        }

        return null;
    }
}
