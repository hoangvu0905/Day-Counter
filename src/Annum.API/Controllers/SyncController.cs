using Annum.API.Extensions;
using Annum.Core.Contracts;
using Annum.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Annum.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class SyncController : ControllerBase
{
    private readonly IServerSyncService _sync;

    public SyncController(IServerSyncService sync) => _sync = sync;

    /// <summary>Pushes a batch of local changes and returns the user's authoritative snapshot.</summary>
    [HttpPost]
    public Task<SyncPullResponse> Push(SyncPushRequest request, CancellationToken cancellationToken)
        => _sync.PushAsync(User.GetUserId(), request, cancellationToken);

    /// <summary>Returns the user's items, optionally only those changed after <paramref name="since"/>.</summary>
    [HttpGet]
    public Task<SyncPullResponse> Pull([FromQuery] DateTime? since, CancellationToken cancellationToken)
        => _sync.PullAsync(User.GetUserId(), since, cancellationToken);
}
