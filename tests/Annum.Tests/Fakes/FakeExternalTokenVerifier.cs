using Annum.Core.Enums;
using Annum.Infrastructure.Auth;

namespace Annum.Tests.Fakes;

/// <summary>Returns a preset identity without any network call, so AuthService is testable.</summary>
public sealed class FakeExternalTokenVerifier : IExternalTokenVerifier
{
    public ExternalUserInfo Result { get; set; } = new(AuthProvider.Google, "ext-id", "ext@test.com", "Ext User");

    public Task<ExternalUserInfo> VerifyAsync(AuthProvider provider, string providerToken, CancellationToken cancellationToken = default)
        => Task.FromResult(Result);
}
