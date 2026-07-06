namespace Annum.Core.Models;

/// <summary>Outcome of a successful authentication: the issued app token and identity (Part 6).</summary>
public sealed record AuthResult(string Token, DateTime ExpiresAtUtc, Guid UserId, string Email);

/// <summary>Summary of a client ↔ server synchronization run (Part 8).</summary>
public sealed record SyncResult(int Pushed, int Pulled, int Conflicts, DateTime ServerTimeUtc);
