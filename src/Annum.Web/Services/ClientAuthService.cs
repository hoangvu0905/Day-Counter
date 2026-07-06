using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Annum.Core.Interfaces;
using Blazored.LocalStorage;

namespace Annum.Web.Services;

/// <summary>
/// Client authentication: register/login against the API, persists the JWT, and triggers a sync
/// on successful sign-in so local anonymous data flows up to the server.
/// </summary>
public sealed class ClientAuthService
{
    private const string TokenKey = "annum.auth";

    private readonly HttpClient _http;
    private readonly ILocalStorageService _storage;
    private readonly ISyncService _sync;

    public ClientAuthService(HttpClient http, ILocalStorageService storage, ISyncService sync)
    {
        _http = http;
        _storage = storage;
        _sync = sync;
    }

    public Guid? UserId { get; private set; }
    public string? Email { get; private set; }
    public bool IsAuthenticated => UserId is not null;

    public event Action? AuthChanged;

    /// <summary>Restores a saved session (if any) on startup.</summary>
    public async Task InitializeAsync()
    {
        var saved = await _storage.GetItemAsync<TokenResponse>(TokenKey);
        if (saved is not null)
        {
            ApplySession(saved);
        }
    }

    public Task<bool> LoginAsync(string email, string password, CancellationToken ct = default)
        => AuthenticateAsync("api/auth/login", email, password, ct);

    public Task<bool> RegisterAsync(string email, string password, CancellationToken ct = default)
        => AuthenticateAsync("api/auth/register", email, password, ct);

    public async Task LogoutAsync()
    {
        await _storage.RemoveItemAsync(TokenKey);
        UserId = null;
        Email = null;
        _http.DefaultRequestHeaders.Authorization = null;
        AuthChanged?.Invoke();
    }

    private async Task<bool> AuthenticateAsync(string endpoint, string email, string password, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync(endpoint, new LoginRequest(email, password), ct);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Conflict or HttpStatusCode.BadRequest)
        {
            return false;
        }
        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(ct);
        if (token is null)
        {
            return false;
        }

        await _storage.SetItemAsync(TokenKey, token, ct);
        ApplySession(token);

        // Push local anonymous data up and pull the authoritative snapshot.
        await _sync.SyncAsync(token.UserId, ct);

        AuthChanged?.Invoke();
        return true;
    }

    private void ApplySession(TokenResponse token)
    {
        UserId = token.UserId;
        Email = token.Email;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
    }
}
