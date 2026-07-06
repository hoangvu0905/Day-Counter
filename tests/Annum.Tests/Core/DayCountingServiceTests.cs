using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Services;
using Annum.Tests.Fakes;
using FluentAssertions;
using Xunit;

namespace Annum.Tests.Core;

public class DayCountingServiceTests
{
    private static DayCounterItem Counter(DateOnly target, bool includeCurrentDay = false, bool countDown = false)
        => new()
        {
            Id = Guid.NewGuid(),
            Title = "test",
            ColorHex = "#111111",
            TargetDate = target.ToDateTime(TimeOnly.MinValue),
            IncludeCurrentDay = includeCurrentDay,
            CountDown = countDown,
        };

    private static DayCountingService ServiceOn(DateOnly today) => new(new FakeDateTimeProvider(today));

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void GetIndexForDate_On_Target_Reflects_IncludeCurrentDay(bool includeCurrentDay, int expected)
    {
        var target = new DateOnly(2024, 6, 10);
        var svc = ServiceOn(target);

        svc.GetIndexForDate(Counter(target, includeCurrentDay), target).Should().Be(expected);
    }

    [Theory]
    [InlineData(false, 5)]
    [InlineData(true, 6)]
    public void GetIndexForDate_Forward_Increments(bool includeCurrentDay, int expected)
    {
        var target = new DateOnly(2024, 6, 10);
        var svc = ServiceOn(target);

        svc.GetIndexForDate(Counter(target, includeCurrentDay), target.AddDays(5)).Should().Be(expected);
    }

    [Theory]
    [InlineData(1, -1)]
    [InlineData(3, -3)]
    public void GetIndexForDate_Before_Target_Is_Negative_Delta(int daysBefore, int expected)
    {
        var target = new DateOnly(2024, 6, 10);
        var svc = ServiceOn(target);

        svc.GetIndexForDate(Counter(target), target.AddDays(-daysBefore)).Should().Be(expected);
    }

    [Fact]
    public void GetCountForToday_Past_Target_Reports_Days_Passed()
    {
        var target = new DateOnly(2020, 1, 1);
        var svc = ServiceOn(target.AddDays(500));

        var result = svc.GetCountForToday(Counter(target));

        result.Direction.Should().Be(CountDirection.Passed);
        result.TotalDays.Should().Be(500);
        result.DisplayText.Should().Be("500 days passed");
    }

    [Fact]
    public void GetCountForToday_Future_Target_Reports_Days_Left()
    {
        var target = new DateOnly(2030, 1, 1);
        var svc = ServiceOn(target.AddDays(-45));

        var result = svc.GetCountForToday(Counter(target));

        result.Direction.Should().Be(CountDirection.Remaining);
        result.TotalDays.Should().Be(45);
        result.DisplayText.Should().Be("45 days left");
    }

    [Fact]
    public void GetCountForToday_On_Target_Reports_Today()
    {
        var target = new DateOnly(2024, 6, 10);
        var svc = ServiceOn(target);

        svc.GetCountForToday(Counter(target)).Direction.Should().Be(CountDirection.Today);
    }

    [Theory]
    [InlineData(1, "1 day passed")]
    public void GetCountForToday_Uses_Singular_Day(int daysAfter, string expected)
    {
        var target = new DateOnly(2024, 6, 10);
        var svc = ServiceOn(target.AddDays(daysAfter));

        svc.GetCountForToday(Counter(target)).DisplayText.Should().Be(expected);
    }

    [Fact]
    public void GetBreakdown_Matches_Plan_Example_1y4m15d()
    {
        var target = new DateOnly(2020, 1, 15);
        var svc = ServiceOn(new DateOnly(2021, 5, 30));

        var breakdown = svc.GetBreakdown(Counter(target));

        (breakdown.Years, breakdown.Months, breakdown.Days).Should().Be((1, 4, 15));
        breakdown.ToString().Should().Be("1 year, 4 months, 15 days");
    }

    [Fact]
    public void GetBreakdown_Handles_Month_Borrow_Across_Leap_February()
    {
        var target = new DateOnly(2020, 1, 31);
        var svc = ServiceOn(new DateOnly(2020, 3, 1));

        var breakdown = svc.GetBreakdown(Counter(target));

        (breakdown.Years, breakdown.Months, breakdown.Days).Should().Be((0, 1, 1));
    }

    [Fact]
    public void GetBreakdown_Same_Date_Is_Zero()
    {
        var target = new DateOnly(2024, 6, 10);
        var svc = ServiceOn(target);

        var breakdown = svc.GetBreakdown(Counter(target));

        (breakdown.Years, breakdown.Months, breakdown.Days, breakdown.TotalDays).Should().Be((0, 0, 0, 0));
        breakdown.ToString().Should().Be("0 days");
    }

    [Fact]
    public void GetBreakdown_Leap_Day_Anniversary_Clamps_To_One_Year()
    {
        var target = new DateOnly(2020, 2, 29);
        var svc = ServiceOn(new DateOnly(2021, 2, 28));

        svc.GetBreakdown(Counter(target)).Years.Should().Be(1);
    }
}
