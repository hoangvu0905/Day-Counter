using Annum.Mobile.ViewModels;

namespace Annum.Mobile.Views;

public partial class BreakdownPage : ContentPage
{
    private readonly BreakdownViewModel _viewModel;

    public BreakdownPage(BreakdownViewModel viewModel)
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
