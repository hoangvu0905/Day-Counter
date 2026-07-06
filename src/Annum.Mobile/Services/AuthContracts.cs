namespace Annum.Mobile.Services;

// Mobile-local copies of the API's auth DTOs (Annum.Mobile references Core/Infrastructure, not Annum.API).
public sealed record LoginRequest(string Email, string Password);

public sealed record TokenResponse(string Token, DateTime ExpiresAtUtc, Guid UserId, string Email);
