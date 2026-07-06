using Annum.Core.Contracts;
using Annum.Core.Enums;
using Annum.Infrastructure.Persistence;
using Annum.Infrastructure.Repositories;
using Annum.Infrastructure.Sync;
using Annum.Tests.Fakes;
using FluentAssertions;
using Xunit;

namespace Annum.Tests.Sync;

public class ServerSyncServiceTests
{
    private static ServerSyncService BuildService(AnnumDbContext ctx)
        => new(new DayCounterRepository(ctx), new EfUnitOfWork(ctx), new FakeDateTimeProvider(new DateOnly(2024, 6, 1)));

    private static DateTime At(int day) => new(2024, 6, day, 0, 0, 0, DateTimeKind.Utc);

    private static SyncItemDto Item(Guid id, string title, DateTime modified, bool primary = false, bool delete = false)
        => new(
            id,
            title,
            new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc),
            "#3B82F6",
            IncludeCurrentDay: false,
            CountDown: false,
            IsHiddenFromCalendar: false,
            StopCountingOnEncounter: false,
            IsPrimary: primary,
            LastModifiedUtc: modified,
            SyncStatus: delete ? SyncStatus.PendingDelete : SyncStatus.PendingCreate);

    private static SyncPushRequest Push(params SyncItemDto[] items) => new(items);

    [Fact]
    public async Task Push_Creates_Items_And_Adopts_The_User()
    {
        using var db = new SqliteInMemoryDatabase();
        var userId = Guid.NewGuid();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        await using (var ctx = db.CreateContext())
        {
            await BuildService(ctx).PushAsync(userId, Push(Item(a, "A", At(1)), Item(b, "B", At(2))), default);
        }

        await using (var ctx = db.CreateContext())
        {
            var rows = await new DayCounterRepository(ctx).GetByUserAsync(userId);
            rows.Should().HaveCount(2);
            rows.Should().OnlyContain(r => r.UserId == userId);
        }
    }

    [Fact]
    public async Task Push_Applies_LastWriteWins_By_Timestamp()
    {
        using var db = new SqliteInMemoryDatabase();
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();

        await using (var ctx = db.CreateContext())
            await BuildService(ctx).PushAsync(userId, Push(Item(id, "new", At(2))), default);

        // Older change must be ignored.
        await using (var ctx = db.CreateContext())
            await BuildService(ctx).PushAsync(userId, Push(Item(id, "stale", At(1))), default);

        await using (var ctx = db.CreateContext())
            (await new DayCounterRepository(ctx).GetByIdAsync(id))!.Title.Should().Be("new");

        // Newer change must overwrite.
        await using (var ctx = db.CreateContext())
            await BuildService(ctx).PushAsync(userId, Push(Item(id, "newest", At(3))), default);

        await using (var ctx = db.CreateContext())
            (await new DayCounterRepository(ctx).GetByIdAsync(id))!.Title.Should().Be("newest");
    }

    [Fact]
    public async Task Push_Reconciles_To_A_Single_Primary_Newest_Wins()
    {
        using var db = new SqliteInMemoryDatabase();
        var userId = Guid.NewGuid();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        await using (var ctx = db.CreateContext())
            await BuildService(ctx).PushAsync(userId, Push(Item(a, "A", At(1), primary: true), Item(b, "B", At(2), primary: true)), default);

        await using (var ctx = db.CreateContext())
        {
            var rows = await new DayCounterRepository(ctx).GetByUserAsync(userId);
            rows.Count(r => r.IsPrimary).Should().Be(1);
            rows.Single(r => r.IsPrimary).Id.Should().Be(b); // newest LastModifiedUtc wins
        }
    }

    [Fact]
    public async Task Push_Honors_PendingDelete()
    {
        using var db = new SqliteInMemoryDatabase();
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();

        await using (var ctx = db.CreateContext())
            await BuildService(ctx).PushAsync(userId, Push(Item(id, "A", At(1))), default);

        await using (var ctx = db.CreateContext())
            await BuildService(ctx).PushAsync(userId, Push(Item(id, "A", At(2), delete: true)), default);

        await using (var ctx = db.CreateContext())
            (await new DayCounterRepository(ctx).GetByUserAsync(userId)).Should().BeEmpty();
    }

    [Fact]
    public async Task Pull_Since_Returns_Only_Newer_Items()
    {
        using var db = new SqliteInMemoryDatabase();
        var userId = Guid.NewGuid();
        var older = Guid.NewGuid();
        var newer = Guid.NewGuid();

        await using (var ctx = db.CreateContext())
            await BuildService(ctx).PushAsync(userId, Push(Item(older, "old", At(1)), Item(newer, "new", At(3))), default);

        await using (var ctx = db.CreateContext())
        {
            var response = await BuildService(ctx).PullAsync(userId, At(2), default);
            response.Items.Should().ContainSingle(i => i.Id == newer);
        }
    }
}
