using System.Windows;

namespace Pharmacy.Desktop.Controls;

public partial class ConfirmationDialog : Window
{
    public ConfirmationDialog(string title, string message, string confirmText = "Confirm", bool isDestructive = false)
    {
        InitializeComponent();
        Title = title;
        TitleText.Text = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;

        if (isDestructive && TryFindResource("DangerButtonStyle") is Style dangerStyle)
        {
            ConfirmButton.Style = dangerStyle;
        }
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
