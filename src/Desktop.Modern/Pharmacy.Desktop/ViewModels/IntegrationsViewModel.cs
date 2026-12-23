using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Desktop.Services;

namespace Pharmacy.Desktop.ViewModels;

public sealed record IntegrationLogEntry(string Time, string Target, string Result, int Retries);

public sealed partial class IntegrationsViewModel : ViewModelBase
{
    private readonly IDialogService _dialogService;

    [ObservableProperty] private string _erpStatus = "Connected (Configured)";
    [ObservableProperty] private string _lisStatus = "Not configured";
    [ObservableProperty] private string _paymentsStatus = "Sandbox Ready";
    [ObservableProperty] private string _smsStatus = "Standby";

    [ObservableProperty] private string _connectorUrl = "https://sms.example.com/v1";
    [ObservableProperty] private string _apiKeyMasked = "••••••••7Q2";
    [ObservableProperty] private string _secretMasked = "••••••••";
    [ObservableProperty] private string _retryPolicy = "5 min";

    public ObservableCollection<IntegrationLogEntry> DeliveryLogs { get; } = new()
    {
        new IntegrationLogEntry("09:40", "SMS", "Timeout (Queued Retry)", 2),
        new IntegrationLogEntry("09:31", "ERP", "200 OK", 0),
        new IntegrationLogEntry("09:12", "Payments", "200 OK (Sandbox)", 0)
    };

    public IntegrationsViewModel(IDialogService dialogService)
    {
        _dialogService = dialogService;
    }

    [RelayCommand]
    private void SendTestMessage()
    {
        DeliveryLogs.Insert(0, new IntegrationLogEntry(DateTime.Now.ToString("HH:mm"), "SMS Connector", "Test Queued (Local)", 0));
        _dialogService.ShowInfo("Integration Test", $"Test payload queued for {ConnectorUrl}.\nPOS checkout remains isolated from connector failures.");
    }
}
