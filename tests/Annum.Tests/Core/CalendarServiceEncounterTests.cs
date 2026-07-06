using Annum.Core.Calendar;
using Annum.Core.Entities;
using Annum.Core.Models;
using Annum.Core.Services;
using Annum.Tests.Fakes;
using FluentAssertions;
using Xunit;

namespace Annum.Tests.Core;

/// <summary>
/// The crucial encounter/overlay suite (Part 4). Asserts exact indices, colors, and cell
/// membership for the stop-on-encounter handoff, non-stopping overlap, countdown, hidden
/// counters, chained handoff, and primary-first ordering.
/// </summary>
public class CalendarServiceEncounterTests
{
    private static readonly AppSettings Settings = new() { StartOfWeek = DayOfWeek.Monday, Language = "vi-VN" };

    private static CalendarService BuildService()
    {
        var clock = new FakeDateTimeProvider(new DateOnly(2024, 6, 1));
        var lunar = new LunarCalendarConverter();
        var holidays = new VietnameseHolidayProvider(lunar);
        var counting = new DayCountingService(clock);
        return new CalendarService(clock, lunar, holidays, counting);
    }

    private static DayCounterItem Counter(
        DateOnly target,
        bool stop = false,
        bool countDown = false,
        bool hidden = false,
        bool primary = false,
        string color = "#111111")
        => new()
        {
            Id = Guid.NewGuid(),
            Title = "t",
            ColorHex = color,
            TargetDate = target.ToDateTime(TimeOnly.MinValue),
            StopCountingOnEncounter = stop,
            CountDown = countDown,
            IsHiddenFromCalendar = hidden,
            IsPrimary = primary,
        };

    private static CalendarDayCell Cell(CalendarMonth month, int day)
        => month.Weeks.SelectMany(w => w).First(c => c.SolarDate == new DateOnly(2024, 6, day));

    [Fact]
    public void StopOnEncounter_Hands_Off_Exactly_At_The_Next_Counter_Start()
    {
        var t1 = Counter(new DateOnly(2024, 6, 10), stop: true, color: "#111111");
        var t2 = Counter(new DateOnly(2024, 6, 13), stop: true, color: "#222222");

        var month = BuildService().BuildMonth(2024, 6, new[] { t1, t2 }, Settings);

        Cell(month, 10).Overlays.Should().ContainSingle().Which.Should().Match<CounterOverlay>(o => o.CounterId == t1.Id && o.Index == 0);
        Cell(month, 12).Overlays.Should().ContainSingle().Which.Should().Match<CounterOverlay>(o => o.CounterId == t1.Id && o.Index == 2);
        // Handoff: on 06-13 only T2 renders (T1 stops on the half-open boundary).
        Cell(month, 13).Overlays.Should().ContainSingle().Which.Should().Match<CounterOverlay>(o => o.CounterId == t2.Id && o.Index == 0);
        Cell(month, 14).Overlays.Should().ContainSingle().Which.Should().Match<CounterOverlay>(o => o.CounterId == t2.Id && o.Index == 1);
    }

    [Fact]
    public void NonStopping_Counters_Overlap_In_The_Same_Cell_With_Their_Own_Colors()
    {
        var t1 = Counter(new DateOnly(2024, 6, 10), stop: false, color: "#111111");
        var t2 = Counter(new DateOnly(2024, 6, 13), stop: false, color: "#222222");

        var month = BuildService().BuildMonth(2024, 6, new[] { t1, t2 }, Settings);

        var cell13 = Cell(month, 13);
        cell13.Overlays.Should().HaveCount(2);
        cell13.Overlays.Should().Contain(o => o.CounterId == t1.Id && o.Index == 3 && o.ColorHex == "#111111");
        cell13.Overlays.Should().Contain(o => o.CounterId == t2.Id && o.Index == 0 && o.ColorHex == "#222222");

        var cell14 = Cell(month, 14);
        cell14.Overlays.Should().Contain(o => o.CounterId == t1.Id && o.Index == 4);
        cell14.Overlays.Should().Contain(o => o.CounterId == t2.Id && o.Index == 1);
    }

    [Fact]
    public void CountDown_Renders_Negative_Indices_Before_The_Target()
    {
        var t = Counter(new DateOnly(2024, 6, 15), countDown: true);

        var month = BuildService().BuildMonth(2024, 6, new[] { t }, Settings);

        Cell(month, 14).Overlays.Should().ContainSingle().Which.Index.Should().Be(-1);
        Cell(month, 13).Overlays.Should().ContainSingle().Which.Index.Should().Be(-2);
        Cell(month, 10).Overlays.Should().ContainSingle().Which.Index.Should().Be(-5);
    }

    [Fact]
    public void Without_CountDown_No_Overlay_Before_The_Target()
    {
        var t = Counter(new DateOnly(2024, 6, 15), countDown: false);

        var month = BuildService().BuildMonth(2024, 6, new[] { t }, Settings);

        Cell(month, 14).Overlays.Should().BeEmpty();
    }

    [Fact]
    public void Hidden_Counter_Contributes_No_Overlays()
    {
        var t = Counter(new DateOnly(2024, 6, 10), hidden: true);

        var month = BuildService().BuildMonth(2024, 6, new[] { t }, Settings);

        month.Weeks.SelectMany(w => w).SelectMany(c => c.Overlays).Should().BeEmpty();
    }

    [Fact]
    public void Chained_StopOnEncounter_Produces_Disjoint_Intervals()
    {
        var t1 = Counter(new DateOnly(2024, 6, 1), stop: true, color: "#111111");
        var t2 = Counter(new DateOnly(2024, 6, 5), stop: true, color: "#222222");
        var t3 = Counter(new DateOnly(2024, 6, 10), stop: true, color: "#333333");

        var month = BuildService().BuildMonth(2024, 6, new[] { t1, t2, t3 }, Settings);

        Cell(month, 4).Overlays.Should().ContainSingle().Which.Should().Match<CounterOverlay>(o => o.CounterId == t1.Id && o.Index == 3);
        Cell(month, 5).Overlays.Should().ContainSingle().Which.Should().Match<CounterOverlay>(o => o.CounterId == t2.Id && o.Index == 0);
        Cell(month, 9).Overlays.Should().ContainSingle().Which.Should().Match<CounterOverlay>(o => o.CounterId == t2.Id && o.Index == 4);
        Cell(month, 10).Overlays.Should().ContainSingle().Which.Should().Match<CounterOverlay>(o => o.CounterId == t3.Id && o.Index == 0);
    }

    [Fact]
    public void Primary_Counter_Is_Ordered_First_In_A_Shared_Cell()
    {
        var primary = Counter(new DateOnly(2024, 6, 10), primary: true, color: "#111111");
        var secondary = Counter(new DateOnly(2024, 6, 10), primary: false, color: "#222222");

        var month = BuildService().BuildMonth(2024, 6, new[] { secondary, primary }, Settings);

        var cell = Cell(month, 10);
        cell.Overlays.Should().HaveCount(2);
        cell.Overlays[0].IsPrimary.Should().BeTrue();
        cell.Overlays[0].CounterId.Should().Be(primary.Id);
    }
}
