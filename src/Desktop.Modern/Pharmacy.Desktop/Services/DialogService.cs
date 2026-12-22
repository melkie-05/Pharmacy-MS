using System.Windows;
using Pharmacy.Desktop.Controls;

namespace Pharmacy.Desktop.Services;

public sealed class DialogService : IDialogService
{
    public bool Confirm(string title, string message, string confirmText = "Confirm", bool isDestructive = false)
    {
        var dialog = new ConfirmationDialog(title, message, confirmText, isDestructive)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        return dialog.ShowDialog() == true;
    }

    public void ShowInfo(string title, string message)
    {
        MessageBox.Show(
            System.Windows.Application.Current.MainWindow,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    public void ShowError(string title, string message)
    {
        MessageBox.Show(
            System.Windows.Application.Current.MainWindow,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
