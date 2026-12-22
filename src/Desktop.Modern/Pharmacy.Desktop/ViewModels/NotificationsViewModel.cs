using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class NotificationsViewModel : ViewModelBase
{
    private readonly INotificationService _notificationService;

    public ObservableCollection<AppNotification> Notifications { get; } = new();

    public NotificationsViewModel(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public override async Task InitializeAsync() => await LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        var items = await _notificationService.GetNotificationsAsync();
        Notifications.Clear();
        foreach (var n in items) Notifications.Add(n);
    }

    [RelayCommand]
    private async Task ScanAlertsAsync()
    {
        await _notificationService.GenerateOperationalAlertsAsync();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task MarkReadAsync(AppNotification? item)
    {
        if (item is null) return;
        await _notificationService.MarkAsReadAsync(item.Id);
        await LoadAsync();
    }
}
