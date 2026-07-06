using System.Collections.ObjectModel;
using Annum.Core.Entities;
using Annum.Core.Interfaces;
using Annum.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Annum.Mobile.ViewModels;

public sealed class CountersViewModel : ObservableObject
{
    private readonly ICounterDataService _data;
    private readonly ISyncService _sync;
    private readonly MobileAuthService _auth;

    private Guid _editId;

    public CountersViewModel(ICounterDataService data, ISyncService sync, MobileAuthService auth)
    {
        _data = data;
        _sync = sync;
        _auth = auth;

        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        AddCommand = new RelayCommand(StartAdd);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        CancelCommand = new RelayCommand(() => IsEditing = false);
        DeleteCommand = new AsyncRelayCommand<DayCounterItem>(DeleteAsync);
        MakePrimaryCommand = new AsyncRelayCommand<DayCounterItem>(MakePrimaryAsync);
        SyncCommand = new AsyncRelayCommand(SyncAsync);
    }

    public ObservableCollection<DayCounterItem> Counters { get; } = new();

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand AddCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IRelayCommand CancelCommand { get; }
    public IAsyncRelayCommand<DayCounterItem> DeleteCommand { get; }
    public IAsyncRelayCommand<DayCounterItem> MakePrimaryCommand { get; }
    public IAsyncRelayCommand SyncCommand { get; }

    public bool CanSync => _auth.IsAuthenticated;

    private bool _isEditing;
    public bool IsEditing { get => _isEditing; set => SetProperty(ref _isEditing, value); }

    private string _editTitle = string.Empty;
    public string EditTitle { get => _editTitle; set => SetProperty(ref _editTitle, value); }

    private DateTime _editDate = DateTime.Today;
    public DateTime EditDate { get => _editDate; set => SetProperty(ref _editDate, value); }

    private string _editColor = "#2196F3";
    public string EditColor { get => _editColor; set => SetProperty(ref _editColor, value); }

    private bool _editIncludeCurrentDay;
    public bool EditIncludeCurrentDay { get => _editIncludeCurrentDay; set => SetProperty(ref _editIncludeCurrentDay, value); }

    private bool _editCountDown;
    public bool EditCountDown { get => _editCountDown; set => SetProperty(ref _editCountDown, value); }

    private bool _editHidden;
    public bool EditHidden { get => _editHidden; set => SetProperty(ref _editHidden, value); }

    private bool _editStop;
    public bool EditStop { get => _editStop; set => SetProperty(ref _editStop, value); }

    private bool _editPrimary;
    public bool EditPrimary { get => _editPrimary; set => SetProperty(ref _editPrimary, value); }

    public async Task LoadAsync()
    {
        Counters.Clear();
        foreach (var counter in await _data.GetCountersAsync())
        {
            Counters.Add(counter);
        }
        OnPropertyChanged(nameof(CanSync));
    }

    private void StartAdd()
    {
        _editId = Guid.NewGuid();
        EditTitle = string.Empty;
        EditDate = DateTime.Today;
        EditColor = "#2196F3";
        EditIncludeCurrentDay = EditCountDown = EditHidden = EditStop = EditPrimary = false;
        IsEditing = true;
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(EditTitle))
        {
            return;
        }

        var item = new DayCounterItem
        {
            Id = _editId,
            Title = EditTitle,
            TargetDate = EditDate,
            ColorHex = EditColor,
            IncludeCurrentDay = EditIncludeCurrentDay,
            CountDown = EditCountDown,
            IsHiddenFromCalendar = EditHidden,
            StopCountingOnEncounter = EditStop,
            IsPrimary = EditPrimary,
        };

        await _data.SaveAsync(item);
        IsEditing = false;
        await LoadAsync();
    }

    private async Task DeleteAsync(DayCounterItem? item)
    {
        if (item is null) return;
        await _data.DeleteAsync(item.Id);
        await LoadAsync();
    }

    private async Task MakePrimaryAsync(DayCounterItem? item)
    {
        if (item is null) return;
        item.IsPrimary = true;
        await _data.SaveAsync(item);
        await LoadAsync();
    }

    private async Task SyncAsync()
    {
        if (_auth.UserId is { } userId)
        {
            await _sync.SyncAsync(userId);
            await LoadAsync();
        }
    }
}
