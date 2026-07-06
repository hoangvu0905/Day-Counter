using Annum.Mobile.ViewModels;

namespace Annum.Mobile.Views;

public partial class TotalDaysPage : ContentPage
{
    private readonly TotalDaysViewModel _viewModel;

    public TotalDaysPage(TotalDaysViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
