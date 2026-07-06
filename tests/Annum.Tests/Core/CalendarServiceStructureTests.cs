using Annum.Core.Calendar;
using Annum.Core.Entities;
using Annum.Core.Services;
using Annum.Tests.Fakes;
using FluentAssertions;
using Xunit;

namespace Annum.Tests.Core;

/// <summary>Calendar grid structure: start-of-week alignment, 6×7 shape, today, holiday highlighting.</summary>
public class CalendarServiceStructureTests
{
    private static CalendarService BuildService(DateOnly today)
    {
        var clock = new FakeDateTimeProvider(today);
        var lunar = new LunarCalendarConverter();
        var holidays = new VietnameseHolidayProvider(lunar);
        return new CalendarService(clock, lunar, holidays, new DayCountingService(clock));
    }

    private static AppSettings Settings(DayOfWeek start) => new() { StartOfWeek = start, Language = "vi-VN" };

    [Theory]
    [InlineData(DayOfWeek.Monday)]
    [InlineData(DayOfWeek.Sunday)]
    public void BuildMonth_Aligns_First_Cell_To_StartOfWeek(DayOfWeek start)
    {
        var month = BuildService(new DateOnly(2024, 6, 15))
            .BuildMonth(2024, 6, Array.Empty<DayCounterItem>(), Settings(start));

        month.Weeks[0][0].SolarDate.DayOfWeek.Should().Be(start);
    }

    [Fact]
    public void BuildMonth_Produces_A_6x7_Grid()
    {
        var month = BuildService(new DateOnly(2024, 6, 15))
            .BuildMonth(2024, 6, Array.Empty<DayCounterItem>(), Settings(DayOfWeek.Monday));

        month.Weeks.Should().HaveCount(6);
        month.Weeks.Should().OnlyContain(w => w.Count == 7);
    }

    [Fact]
    public void BuildMonth_Marks_Today()
    {
        var today = new DateOnly(2024, 6, 15);
        var month = BuildService(today).BuildMonth(2024, 6, Array.Empty<DayCounterItem>(), Settings(DayOfWeek.Monday));

        month.Weeks.SelectMany(w => w).Single(c => c.SolarDate == today).IsToday.Should().BeTrue();
    }

    [Fact]
    public void BuildMonth_Highlights_Vietnamese_National_Day()
    {
        var month = BuildService(new DateOnly(2024, 9, 1))
            .BuildMonth(2024, 9, Array.Empty<DayCounterItem>(), Settings(DayOfWeek.Monday));

        var cell = month.Weeks.SelectMany(w => w).Single(c => c.SolarDate == new DateOnly(2024, 9, 2));
        cell.IsHoliday.Should().BeTrue();
        cell.HolidayName.Should().Be("Quốc khánh");
    }

    [Fact]
    public void Hidden_Counter_Is_Excluded_From_Calendar_But_Still_Counts()
    {
        var target = new DateOnly(2020, 1, 1);
        var today = target.AddDays(100);
        var hidden = new DayCounterItem
        {
            Id = Guid.NewGuid(),
            Title = "hidden",
            ColorHex = "#111111",
            TargetDate = target.ToDateTime(TimeOnly.MinValue),
            IsHiddenFromCalendar = true,
        };

        var service = BuildService(today);
        var month = service.BuildMonth(target.Year, target.Month, new[] { hidden }, Settings(DayOfWeek.Monday));

        // No overlay anywhere on the calendar…
        month.Weeks.SelectMany(w => w).SelectMany(c => c.Overlays).Should().BeEmpty();

        // …but the counter still produces a headline count.
        new DayCountingService(new FakeDateTimeProvider(today)).GetCountForToday(hidden).TotalDays.Should().Be(100);
    }
}
