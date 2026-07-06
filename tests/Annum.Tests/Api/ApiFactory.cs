using Annum.Core.Enums;
using Annum.Infrastructure.Auth;
using Annum.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Annum.Tests.Api;

/// <summary>
/// Spins up the real API in-process against an isolated SQLite in-memory database and a
/// test JWT key. The connection is kept open for the factory's lifetime so the schema
/// (created by the app's startup migration) persists across requests.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;

    public ApiFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // NOTE: we intentionally do NOT override the "Jwt" config here. Program.cs reads the
        // signing key eagerly (into a variable) for validation, while JwtTokenService reads it
        // lazily via IOptions. A WebApplicationFactory config override is applied between those
        // two reads, which would sign with one key and validate with another. Using the app's
        // own appsettings key for both keeps issuance and validation consistent.
        builder.ConfigureServices(services =>
        {
            // Replace the SQLite-file DbContext with the shared in-memory connection.
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AnnumDbContext>));
            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<AnnumDbContext>(options => options.UseSqlite(_connection));

            // Never hit the network for external login during tests.
            services.AddScoped<IExternalTokenVerifier, StubExternalTokenVerifier>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
    }

    private sealed class StubExternalTokenVerifier : IExternalTokenVerifier
    {
        public Task<ExternalUserInfo> VerifyAsync(AuthProvider provider, string providerToken, CancellationToken cancellationToken = default)
            => Task.FromResult(new ExternalUserInfo(provider, "stub-id", "stub@test.com", "Stub"));
    }
}
