using System.Windows;
using Pharmacy.Desktop.ViewModels;

namespace Pharmacy.Desktop.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;
    private bool _syncingPassword;

    public LoginWindow(LoginViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.LoginSucceeded += OnLoginSucceeded;
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LoginViewModel.IsPasswordVisible) && !_viewModel.IsPasswordVisible)
            {
                _syncingPassword = true;
                PasswordInputBox.Password = _viewModel.Password;
                _syncingPassword = false;
            }
        };

        Loaded += async (_, _) =>
        {
            await _viewModel.InitializeAsync();
            UsernameBox.Focus();
        };
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (!_syncingPassword)
        {
            _viewModel.Password = PasswordInputBox.Password;
        }
    }

    private void OnLoginSucceeded()
    {
        DialogResult = true;
        Close();
    }
}
