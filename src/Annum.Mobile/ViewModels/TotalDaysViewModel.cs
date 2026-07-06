using Annum.Core.Interfaces;
using Annum.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Annum.Mobile.ViewModels;

public sealed class TotalDaysViewModel : ObservableObject
{
    private readonly ICounterDataService _data;
    private readonly IDayCountingService _counting;

    public TotalDaysViewModel(ICounterDataService data, IDayCountingService counting)
    {
        _data = data;
        _counting = counting;
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public IAsyncRelayCommand RefreshCommand { get; }

    private string _headline = "—";
    public string Headline { get => _headline; private set => SetProperty(ref _headline, value); }

    private string _title = string.Empty;
    public string Title { get => _title; private set => SetProperty(ref _title, value); }

    private Color _accent = Colors.SlateBlue;
    public Color Accent { get => _accent; private set => SetProperty(ref _accent, value); }

    public async Task LoadAsync()
    {
        var primary = await _data.GetPrimaryAsync();
        if (primary is null)
        {
            Headline = "No primary counter";
            Title = "Create a counter to see it here.";
            return;
        }

        var count = _counting.GetCountForToday(primary);
        Headline = count.DisplayText;
        Title = primary.Title;
        Accent = Color.FromArgb(primary.ColorHex);
    }
}
