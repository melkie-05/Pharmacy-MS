using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class BackupRestoreViewModel : ViewModelBase
{
    private readonly IBackupService _backupService;
    private readonly IDialogService _dialogService;
    [ObservableProperty] private string _statusMessage = "Backups are stored locally. Create verified backups regularly.";

    public ObservableCollection<BackupHistory> BackupHistories { get; } = new();

    public BackupRestoreViewModel(IBackupService backupService, IDialogService dialogService)
    {
        _backupService = backupService;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync() => await LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        var items = await _backupService.GetBackupHistoryAsync();
        BackupHistories.Clear();
        foreach (var b in items) BackupHistories.Add(b);
    }

    [RelayCommand]
    private async Task CreateBackupNowAsync()
    {
        var (ok, err, path) = await _backupService.CreateBackupAsync();
        if (!ok) { _dialogService.ShowError("Backup Failed", err); return; }
        StatusMessage = $"Verified backup created: {path}";
        _dialogService.ShowInfo("Backup Created", $"Backup saved and verified.\n{path}");
        await LoadAsync();
    }
}
