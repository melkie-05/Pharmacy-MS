using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class LoginViewModel : ViewModelBase
{
    private readonly IAuthenticationService _authenticationService;
    private readonly IUserSession _userSession;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _isPasswordVisible;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _hasError;

    public event Action? LoginSucceeded;

    public LoginViewModel(IAuthenticationService authenticationService, IUserSession userSession)
    {
        _authenticationService = authenticationService;
        _userSession = userSession;
    }

    [RelayCommand]
    private void TogglePasswordVisibility()
    {
        IsPasswordVisible = !IsPasswordVisible;
    }

    [RelayCommand]
    private async Task SignInAsync()
    {
        HasError = false;
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Please enter both username and password.";
            HasError = true;
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _authenticationService.AuthenticateAsync(Username, Password);
            if (!result.Succeeded || result.Session is null)
            {
                ErrorMessage = result.ErrorMessage;
                HasError = true;
                return;
            }

            _userSession.SignIn(result.Session);
            LoginSucceeded?.Invoke();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Sign-in failed: {ex.Message}";
            HasError = true;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
