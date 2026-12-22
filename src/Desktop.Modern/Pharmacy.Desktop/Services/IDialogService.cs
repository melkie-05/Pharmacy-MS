namespace Pharmacy.Desktop.Services;

public interface IDialogService
{
    bool Confirm(string title, string message, string confirmText = "Confirm", bool isDestructive = false);
    void ShowInfo(string title, string message);
    void ShowError(string title, string message);
}
