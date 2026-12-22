using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class SyncCenterViewModel : ViewModelBase
{
    private readonly ISyncService _syncService;
    private readonly ISystemSettingService _settingService;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private string _connectionStatus = "Standalone Offline-Ready";
    [ObservableProperty] private string _pendingCountDisplay = "0";
    [ObservableProperty] private string _failedCountDisplay = "0";
    [ObservableProperty] private string _syncedCountDisplay = "0";
    [ObservableProperty] private string _centralApiUrl = string.Empty;
    [ObservableProperty] private bool _isCloudSyncEnabled;

    public ObservableCollection<SyncOutboxEvent> OutboxEvents { get; } = new();

    public SyncCenterViewModel(
        ISyncService syncService,
        ISystemSettingService settingService,
        IDialogService dialogService)
    {
        _syncService = syncService;
        _settingService = settingService;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        CentralApiUrl = await _settingService.GetValueAsync("Sync.CentralApiUrl", "https://api.merkezpms.et/v1");
        var enabledStr = await _settingService.GetValueAsync("Sync.Enabled", "false");
        IsCloudSyncEnabled = bool.TryParse(enabledStr, out var enabled) && enabled;
        ConnectionStatus = IsCloudSyncEnabled ? "Cloud Sync Enabled" : "Standalone Local Mode";

        await LoadOutboxAsync();
    }

    [RelayCommand]
    private async Task LoadOutboxAsync()
    {
        var events = await _syncService.GetOutboxEventsAsync();
        OutboxEvents.Clear();
        foreach (var e in events) OutboxEvents.Add(e);

        PendingCountDisplay = events.Count(e => e.Status == "Pending").ToString();
        FailedCountDisplay = events.Count(e => e.Status == "Failed" || e.Status == "Conflict").ToString();
        SyncedCountDisplay = events.Count(e => e.Status == "Synced").ToString();
    }

    [RelayCommand]
    private async Task SaveSyncConfigAsync()
    {
        await _settingService.SetValueAsync("Sync.CentralApiUrl", CentralApiUrl, "Sync");
        await _settingService.SetValueAsync("Sync.Enabled", IsCloudSyncEnabled.ToString(), "Sync", "Boolean");
        ConnectionStatus = IsCloudSyncEnabled ? "Cloud Sync Configured (Waiting Server)" : "Standalone Local Mode";
        _dialogService.ShowInfo("Sync Configuration Saved", "Local operations will continue uninterrupted offline. Queued outbox events use idempotency keys when central sync connects.");
    }

    [RelayCommand]
    private void TestSyncNow()
    {
        _dialogService.ShowInfo(
            "Offline Continuity Active",
            $"Current Mode: {ConnectionStatus}\nPending Outbox Events: {PendingCountDisplay}\n\nAll sales, stock movements, and prescriptions are safely committed to your local SQLite database.");
    }
}
