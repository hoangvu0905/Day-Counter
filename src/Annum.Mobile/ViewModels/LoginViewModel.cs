using Annum.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Annum.Mobile.ViewModels;

public sealed class LoginViewModel : ObservableObject
{
    private readonly MobileAuthService _auth;

    public LoginViewModel(MobileAuthService auth)
    {
        _auth = auth;
        LoginCommand = new AsyncRelayCommand(() => RunAsync(_auth.LoginAsync));
        RegisterCommand = new AsyncRelayCommand(() => RunAsync(_auth.RegisterAsync));
        LogoutCommand = new RelayCommand(() =>
        {
            _auth.Logout();
            Message = "Signed out.";
            RefreshState();
        });
    }

    public IAsyncRelayCommand LoginCommand { get; }
    public IAsyncRelayCommand RegisterCommand { get; }
    public IRelayCommand LogoutCommand { get; }

    public bool IsAuthenticated => _auth.IsAuthenticated;
    public string CurrentEmail => _auth.Email ?? string.Empty;

    private string _email = string.Empty;
    public string Email { get => _email; set => SetProperty(ref _email, value); }

    private string _password = string.Empty;
    public string Password { get => _password; set => SetProperty(ref _password, value); }

    private string? _message;
    public string? Message { get => _message; private set => SetProperty(ref _message, value); }

    private async Task RunAsync(Func<string, string, CancellationToken, Task<bool>> action)
    {
        Message = null;
        try
        {
            var ok = await action(Email, Password, CancellationToken.None);
            Message = ok ? "Signed in and synced." : "Authentication failed.";
        }
        catch (Exception ex)
        {
            Message = ex.Message;
        }
        RefreshState();
    }

    private void RefreshState()
    {
        OnPropertyChanged(nameof(IsAuthenticated));
        OnPropertyChanged(nameof(CurrentEmail));
    }
}
