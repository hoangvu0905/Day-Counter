using Annum.Core.Interfaces;
using Annum.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Annum.Mobile.ViewModels;

public sealed class BreakdownViewModel : ObservableObject
{
    private readonly ICounterDataService _data;
    private readonly IDayCountingService _counting;

    public BreakdownViewModel(ICounterDataService data, IDayCountingService counting)
    {
        _data = data;
        _counting = counting;
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public IAsyncRelayCommand RefreshCommand { get; }

    private string _breakdown = "—";
    public string Breakdown { get => _breakdown; private set => SetProperty(ref _breakdown, value); }

    private string _title = string.Empty;
    public string Title { get => _title; private set => SetProperty(ref _title, value); }

    public async Task LoadAsync()
    {
        var primary = await _data.GetPrimaryAsync();
        if (primary is null)
        {
            Breakdown = "No primary counter";
            Title = string.Empty;
            return;
        }

        Breakdown = _counting.GetBreakdown(primary).ToString();
        Title = primary.Title;
    }
}
