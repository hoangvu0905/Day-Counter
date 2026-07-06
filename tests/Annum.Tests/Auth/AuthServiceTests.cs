using Annum.Core.Enums;
using Annum.Infrastructure.Auth;
using Annum.Infrastructure.Persistence;
using Annum.Infrastructure.Repositories;
using Annum.Tests.Fakes;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Annum.Tests.Auth;

public class AuthServiceTests
{
    private static readonly JwtOptions Jwt = new()
    {
        Issuer = "annum-test",
        Audience = "annum-test",
        Key = "auth-service-test-signing-key-0123456789ABCD",
        ExpiryMinutes = 60,
    };

    private static AuthService BuildService(AnnumDbContext ctx, IExternalTokenVerifier verifier)
    {
        var clock = new FakeDateTimeProvider(new DateOnly(2024, 6, 1));
        var options = Options.Create(Jwt);
        return new AuthService(
            new UserRepository(ctx),
            new EfUnitOfWork(ctx),
            new PasswordHasher(),
            new JwtTokenService(options, clock),
            verifier,
            clock,
            options);
    }

    [Fact]
    public async Task Register_Then_Login_Succeeds_And_Normalizes_Email()
    {
        using var db = new SqliteInMemoryDatabase();
        var verifier = new FakeExternalTokenVerifier();

        await using (var ctx = db.CreateContext())
        {
            var registration = await BuildService(ctx, verifier).RegisterAsync("User@Test.com", "P@ssw0rd!");
            registration.Token.Should().NotBeNullOrEmpty();
            registration.Email.Should().Be("user@test.com");
        }

        await using (var ctx = db.CreateContext())
        {
            var login = await BuildService(ctx, verifier).LoginAsync("user@test.com", "P@ssw0rd!");
            login.UserId.Should().NotBeEmpty();
        }
    }

    [Fact]
    public async Task Login_With_Wrong_Password_Throws()
    {
        using var db = new SqliteInMemoryDatabase();
        var verifier = new FakeExternalTokenVerifier();

        await using var ctx = db.CreateContext();
        var service = BuildService(ctx, verifier);
        await service.RegisterAsync("a@test.com", "right-password");

        var act = async () => await service.LoginAsync("a@test.com", "wrong-password");

        await act.Should().ThrowAsync<AuthException>();
    }

    [Fact]
    public async Task Register_Duplicate_Email_Throws()
    {
        using var db = new SqliteInMemoryDatabase();
        var verifier = new FakeExternalTokenVerifier();

        await using (var ctx = db.CreateContext())
        {
            await BuildService(ctx, verifier).RegisterAsync("dup@test.com", "pw123456");
        }

        await using (var ctx = db.CreateContext())
        {
            var act = async () => await BuildService(ctx, verifier).RegisterAsync("dup@test.com", "pw123456");
            await act.Should().ThrowAsync<AuthException>();
        }
    }

    [Fact]
    public async Task ExternalLogin_Creates_User_Once_And_Reuses_It()
    {
        using var db = new SqliteInMemoryDatabase();
        var verifier = new FakeExternalTokenVerifier
        {
            Result = new ExternalUserInfo(AuthProvider.Google, "google-123", "ext@test.com", "Ext User"),
        };

        Guid firstUserId;
        await using (var ctx = db.CreateContext())
        {
            var result = await BuildService(ctx, verifier).ExternalLoginAsync(AuthProvider.Google, "token");
            result.Email.Should().Be("ext@test.com");
            firstUserId = result.UserId;
        }

        await using (var ctx = db.CreateContext())
        {
            var again = await BuildService(ctx, verifier).ExternalLoginAsync(AuthProvider.Google, "token");
            again.UserId.Should().Be(firstUserId);
        }
    }
}
