using System.Collections.ObjectModel;
using Annum.Core.Entities;
using Annum.Core.Interfaces;
using Annum.Core.Models;
using Annum.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Annum.Mobile.ViewModels;

public sealed class CalendarViewModel : ObservableObject
{
    private readonly ICounterDataService _data;
    private readonly ICalendarService _calendar;

    private int _year;
    private int _month;
    private AppSettings _settings = new();

    public CalendarViewModel(ICounterDataService data, ICalendarService calendar)
    {
        _data = data;
        _calendar = calendar;

        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        PrevCommand = new AsyncRelayCommand(() => ShiftAsync(-1));
        NextCommand = new AsyncRelayCommand(() => ShiftAsync(1));

        var today = DateTime.Today;
        _year = today.Year;
        _month = today.Month;
    }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IAsyncRelayCommand PrevCommand { get; }
    public IAsyncRelayCommand NextCommand { get; }

    public ObservableCollection<CalendarCellVm> Cells { get; } = new();

    private string _monthTitle = string.Empty;
    public string MonthTitle { get => _monthTitle; private set => SetProperty(ref _monthTitle, value); }

    public async Task LoadAsync()
    {
        _settings = await _data.GetSettingsAsync();
        var counters = await _data.GetCountersAsync();
        var month = _calendar.BuildMonth(_year, _month, counters, _settings);

        MonthTitle = $"{_month:00}/{_year}";
        Cells.Clear();
        foreach (var week in month.Weeks)
        {
            foreach (var cell in week)
            {
                Cells.Add(new CalendarCellVm(cell));
            }
        }
    }

    private async Task ShiftAsync(int delta)
    {
        var d = new DateOnly(_year, _month, 1).AddMonths(delta);
        _year = d.Year;
        _month = d.Month;
        await LoadAsync();
    }
}

/// <summary>Display projection of a calendar day cell for the mobile grid.</summary>
public sealed class CalendarCellVm
{
    public CalendarCellVm(CalendarDayCell cell)
    {
        Day = cell.SolarDate.Day.ToString();
        Lunar = cell.LunarDay == 1 ? $"{cell.LunarDay}/{cell.LunarMonth}" : cell.LunarDay.ToString();
        InMonth = cell.IsCurrentMonth;
        Background = cell.IsToday ? Color.FromArgb("#E3F2FD") : Colors.Transparent;
        TextColor = cell.IsCurrentMonth ? Colors.Black : Colors.Silver;
        Overlays = cell.Overlays
            .Select(o => new OverlayVm(o.Index.ToString(), Color.FromArgb(o.ColorHex)))
            .ToList();
    }

    public string Day { get; }
    public string Lunar { get; }
    public bool InMonth { get; }
    public Color Background { get; }
    public Color TextColor { get; }
    public IReadOnlyList<OverlayVm> Overlays { get; }
}

public sealed record OverlayVm(string Index, Color Color);
