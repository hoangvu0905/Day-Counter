using Annum.API.Contracts;
using Annum.API.Extensions;
using Annum.Core.Entities;
using Annum.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Annum.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class SettingsController : ControllerBase
{
    private readonly IAppSettingsRepository _repo;
    private readonly IUnitOfWork _uow;

    public SettingsController(IAppSettingsRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    [HttpGet]
    public async Task<ActionResult<AppSettingsDto>> Get(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var settings = await _repo.GetByUserAsync(userId, cancellationToken);
        if (settings is null)
        {
            settings = new AppSettings { Id = Guid.NewGuid(), UserId = userId };
            await _repo.AddAsync(settings, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
        }

        return Ok(settings.ToDto());
    }

    [HttpPut]
    public async Task<ActionResult<AppSettingsDto>> Update(AppSettingsDto dto, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var settings = await _repo.GetByUserAsync(userId, cancellationToken);
        if (settings is null)
        {
            settings = new AppSettings
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                StartOfWeek = dto.StartOfWeek,
                Language = dto.Language,
            };
            await _repo.AddAsync(settings, cancellationToken);
        }
        else
        {
            settings.StartOfWeek = dto.StartOfWeek;
            settings.Language = dto.Language;
            _repo.Update(settings);
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return Ok(settings.ToDto());
    }
}
