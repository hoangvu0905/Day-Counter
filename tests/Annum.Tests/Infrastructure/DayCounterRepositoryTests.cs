using Annum.Core.Entities;
using Annum.Infrastructure.Repositories;
using Annum.Tests.Fakes;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Annum.Tests.Infrastructure;

public class DayCounterRepositoryTests
{
    private static DayCounterItem NewCounter(Guid? userId, bool primary = false)
        => new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "counter",
            ColorHex = "#123456",
            TargetDate = new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc),
            IsPrimary = primary,
            LastModifiedUtc = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc),
        };

    [Fact]
    public async Task Add_Then_GetById_RoundTrips_Across_Contexts_Via_UnitOfWork()
    {
        using var db = new SqliteInMemoryDatabase();
        var counter = NewCounter(Guid.NewGuid());

        await using (var ctx = db.CreateContext())
        {
            var repo = new DayCounterRepository(ctx);
            var uow = new EfUnitOfWork(ctx);
            await repo.AddAsync(counter);
            await uow.SaveChangesAsync();
        }

        await using (var ctx = db.CreateContext())
        {
            var loaded = await new DayCounterRepository(ctx).GetByIdAsync(counter.Id);

            loaded.Should().NotBeNull();
            loaded!.Title.Should().Be("counter");
            loaded.ColorHex.Should().Be("#123456");
        }
    }

    [Fact]
    public async Task GetByUser_Filters_By_Owner()
    {
        using var db = new SqliteInMemoryDatabase();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        await using (var ctx = db.CreateContext())
        {
            var repo = new DayCounterRepository(ctx);
            await repo.AddAsync(NewCounter(userA));
            await repo.AddAsync(NewCounter(userA));
            await repo.AddAsync(NewCounter(userB));
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = db.CreateContext())
        {
            var repo = new DayCounterRepository(ctx);
            (await repo.GetByUserAsync(userA)).Should().HaveCount(2);
            (await repo.GetByUserAsync(userB)).Should().HaveCount(1);
        }
    }

    [Fact]
    public async Task GetPrimary_Returns_The_Primary_Counter()
    {
        using var db = new SqliteInMemoryDatabase();
        var userId = Guid.NewGuid();
        var primary = NewCounter(userId, primary: true);

        await using (var ctx = db.CreateContext())
        {
            var repo = new DayCounterRepository(ctx);
            await repo.AddAsync(NewCounter(userId));
            await repo.AddAsync(primary);
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = db.CreateContext())
        {
            var found = await new DayCounterRepository(ctx).GetPrimaryAsync(userId);
            found!.Id.Should().Be(primary.Id);
        }
    }

    [Fact]
    public async Task Two_Primary_Counters_For_Same_User_Violate_The_Unique_Index()
    {
        using var db = new SqliteInMemoryDatabase();
        var userId = Guid.NewGuid();

        await using var ctx = db.CreateContext();
        ctx.DayCounters.Add(NewCounter(userId, primary: true));
        ctx.DayCounters.Add(NewCounter(userId, primary: true));

        var act = async () => await ctx.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
