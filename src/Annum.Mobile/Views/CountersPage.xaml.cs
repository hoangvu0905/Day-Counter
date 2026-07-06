using Annum.Mobile.ViewModels;

namespace Annum.Mobile.Views;

public partial class CountersPage : ContentPage
{
    private readonly CountersViewModel _viewModel;

    public CountersPage(CountersViewModel viewModel)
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
