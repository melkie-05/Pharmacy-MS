using System.Windows;
using Pharmacy.Application.Abstractions;

namespace Pharmacy.Desktop.Views;

public partial class ChangePasswordDialog : Window
{
    private readonly IAuthenticationService _authenticationService;
    private readonly Guid _userId;

    public ChangePasswordDialog(IAuthenticationService authenticationService, Guid userId)
    {
        InitializeComponent();
        _authenticationService = authenticationService;
        _userId = userId;
        Loaded += (_, _) => CurrentPasswordBox.Focus();
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        ErrorBanner.Visibility = Visibility.Collapsed;

        var current = CurrentPasswordBox.Password;
        var next = NewPasswordBox.Password;
        var confirm = ConfirmPasswordBox.Password;

        if (next != confirm)
        {
            ShowError("New password and confirmation do not match.");
            return;
        }

        var (succeeded, error) = await _authenticationService.ChangePasswordAsync(_userId, current, next);
        if (!succeeded)
        {
            ShowError(error);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorBanner.Visibility = Visibility.Visible;
    }
}
