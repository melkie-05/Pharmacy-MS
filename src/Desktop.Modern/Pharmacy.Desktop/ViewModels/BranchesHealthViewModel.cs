using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class BranchesHealthViewModel : ViewModelBase
{
    private readonly IOrganizationService _organizationService;
    private readonly ISyncService _syncService;
    public ObservableCollection<Branch> Branches { get; } = new();
    public ObservableCollection<Device> Devices { get; } = new();
    [ObservableProperty] private Branch? _selectedBranch;
    [ObservableProperty] private string _syncStatus = "Local only";

    public BranchesHealthViewModel(IOrganizationService organizationService, ISyncService syncService)
    { _organizationService = organizationService; _syncService = syncService; }

    public override async Task InitializeAsync() => await LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        var branches = await _organizationService.GetBranchesAsync();
        Branches.Clear(); foreach (var b in branches) Branches.Add(b);
        SelectedBranch ??= Branches.FirstOrDefault();
        var devices = await _organizationService.GetDevicesAsync();
        Devices.Clear(); foreach (var d in devices) Devices.Add(d);
        var outbox = await _syncService.GetOutboxEventsAsync();
        var pending = outbox.Count(e => e.Status == "Pending");
        SyncStatus = pending == 0 ? "Healthy - no pending outbox" : $"{pending} pending outbox events";
    }
}
