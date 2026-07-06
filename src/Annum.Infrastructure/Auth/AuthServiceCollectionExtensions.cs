using Annum.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Annum.Infrastructure.Auth;

public static class AuthServiceCollectionExtensions
{
    /// <summary>
    /// Registers authentication services: password hashing, JWT issuance, external token
    /// verification (typed HttpClient), and the auth orchestrator. Binds "Jwt" and "Auth"
    /// configuration sections.
    /// </summary>
    public static IServiceCollection AddAnnumAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.Configure<ExternalAuthOptions>(configuration.GetSection("Auth"));

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddHttpClient<IExternalTokenVerifier, ExternalTokenVerifier>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}
