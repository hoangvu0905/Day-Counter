using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Annum.API.Contracts;
using FluentAssertions;
using Xunit;

namespace Annum.Tests.Api;

public class CountersApiTests
{
    private static async Task<string> RegisterAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new AuthRequest(email, "P@ssw0rd!"));
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return body!.Token;
    }

    private static async Task<DayCounterDto> CreateCounterAsync(HttpClient client, string title, bool primary)
    {
        var dto = new DayCounterDto(
            Id: Guid.Empty,
            Title: title,
            TargetDate: new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc),
            ColorHex: "#3B82F6",
            IncludeCurrentDay: false,
            CountDown: false,
            IsHiddenFromCalendar: false,
            StopCountingOnEncounter: false,
            IsPrimary: primary,
            LastModifiedUtc: default);

        var response = await client.PostAsJsonAsync("/api/counters", dto);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DayCounterDto>())!;
    }

    [Fact]
    public async Task Anonymous_Request_To_Counters_Is_Unauthorized()
    {
        using var factory = new ApiFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/counters");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task First_Counter_Is_Auto_Primary_And_Second_Is_Not()
    {
        using var factory = new ApiFactory();
        var client = factory.CreateClient();
        var token = await RegisterAsync(client, "first@test.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var first = await CreateCounterAsync(client, "First", primary: false);
        var second = await CreateCounterAsync(client, "Second", primary: false);

        first.IsPrimary.Should().BeTrue("the first counter created is automatically primary");
        second.IsPrimary.Should().BeFalse();
    }

    [Fact]
    public async Task Setting_A_New_Primary_Clears_The_Previous_One()
    {
        using var factory = new ApiFactory();
        var client = factory.CreateClient();
        var token = await RegisterAsync(client, "primary@test.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var first = await CreateCounterAsync(client, "First", primary: false);   // auto-primary
        var second = await CreateCounterAsync(client, "Second", primary: false);

        var promote = await client.PutAsJsonAsync($"/api/counters/{second.Id}", second with { IsPrimary = true });
        promote.EnsureSuccessStatusCode();

        var counters = await client.GetFromJsonAsync<List<DayCounterDto>>("/api/counters");
        counters!.Single(c => c.Id == second.Id).IsPrimary.Should().BeTrue();
        counters!.Single(c => c.Id == first.Id).IsPrimary.Should().BeFalse();
    }
}
