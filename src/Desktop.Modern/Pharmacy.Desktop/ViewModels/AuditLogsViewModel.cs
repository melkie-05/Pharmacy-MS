using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class AuditLogsViewModel : ViewModelBase
{
    private readonly IAuditService _auditService;
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _selectedAction = "All";
    [ObservableProperty] private AuditLog? _selectedLog;

    public ObservableCollection<AuditLog> Logs { get; } = new();
    public ObservableCollection<string> ActionFilters { get; } = new() { "All","LoginSucceeded","LoginFailed","AccountLocked","PasswordChanged","PasswordReset","UserCreated","UserUpdated","UserActivated","UserDeactivated","UserUnlocked","RolePermissionsUpdated" };

    public AuditLogsViewModel(IAuditService auditService) { _auditService = auditService; }

    public override async Task InitializeAsync() => await LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        var logs = await _auditService.GetLogsAsync(SearchQuery, SelectedAction, 500);
        Logs.Clear();
        foreach (var l in logs) Logs.Add(l);
    }
}
