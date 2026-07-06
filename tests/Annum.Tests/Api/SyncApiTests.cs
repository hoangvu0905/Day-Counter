using System.Net.Http.Headers;
using System.Net.Http.Json;
using Annum.API.Contracts;
using Annum.Core.Contracts;
using Annum.Core.Enums;
using FluentAssertions;
using Xunit;

namespace Annum.Tests.Api;

public class SyncApiTests
{
    private static async Task<HttpClient> AuthenticatedClientAsync(ApiFactory factory, string email)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new AuthRequest(email, "P@ssw0rd!"));
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    [Fact]
    public async Task Push_Then_Pull_Round_Trips_Through_The_Endpoint()
    {
        using var factory = new ApiFactory();
        var client = await AuthenticatedClientAsync(factory, "sync@test.com");

        var item = new SyncItemDto(
            Id: Guid.NewGuid(),
            Title: "Synced",
            TargetDate: new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc),
            ColorHex: "#3B82F6",
            IncludeCurrentDay: false,
            CountDown: false,
            IsHiddenFromCalendar: false,
            StopCountingOnEncounter: false,
            IsPrimary: true,
            LastModifiedUtc: new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            SyncStatus: SyncStatus.PendingCreate);

        var pushResponse = await client.PostAsJsonAsync("/api/sync", new SyncPushRequest(new[] { item }));
        pushResponse.EnsureSuccessStatusCode();

        var pushed = await pushResponse.Content.ReadFromJsonAsync<SyncPullResponse>();
        pushed!.Items.Should().ContainSingle(i => i.Id == item.Id && i.IsPrimary);

        var pulled = await client.GetFromJsonAsync<SyncPullResponse>("/api/sync");
        pulled!.Items.Should().ContainSingle(i => i.Id == item.Id);
    }

    [Fact]
    public async Task Anonymous_Sync_Is_Unauthorized()
    {
        using var factory = new ApiFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/sync");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
    }
}
