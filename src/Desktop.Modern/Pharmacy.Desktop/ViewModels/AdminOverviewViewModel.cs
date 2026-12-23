using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class AdminOverviewViewModel : ViewModelBase
{
    private readonly IReportService _reportService;
    private readonly IOrganizationService _organizationService;
    private readonly IInventoryService _inventoryService;
    private readonly ISyncService _syncService;

    [ObservableProperty] private string _totalSales = "0.00 ETB";
    [ObservableProperty] private string _grossMargin = "0.00 ETB";
    [ObservableProperty] private string _stockValue = "0.00 ETB";
    [ObservableProperty] private string _expiryExposure = "0";
    [ObservableProperty] private string _syncFreshness = "-";
    [ObservableProperty] private string _branchSummary = "-";
    public ObservableCollection<Branch> Branches { get; } = new();

    public AdminOverviewViewModel(IReportService reportService, IOrganizationService organizationService, IInventoryService inventoryService, ISyncService syncService)
    { _reportService = reportService; _organizationService = organizationService; _inventoryService = inventoryService; _syncService = syncService; }

    public override async Task InitializeAsync() => await RefreshAsync();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        var branches = await _organizationService.GetBranchesAsync();
        Branches.Clear(); foreach (var b in branches) Branches.Add(b);
        var branchId = branches.FirstOrDefault()?.Id ?? Guid.Empty;
        var warehouses = await _organizationService.GetWarehousesAsync(branchId);
        var whId = warehouses.FirstOrDefault()?.Id ?? Guid.Empty;
        var summary = await _reportService.GetDashboardSummaryAsync(whId, Guid.Empty);
        TotalSales = $"{summary.TodaySales:N2} ETB";
        GrossMargin = $"{summary.TodayGrossMarginEstimate:N2} ETB";
        var balances = await _inventoryService.GetStockBalancesAsync();
        StockValue = $"{balances.Sum(b => b.OnHandQuantity * b.UnitCost):N2} ETB";
        ExpiryExposure = (summary.ExpiredStockCount + summary.NearExpiryCount).ToString();
        var outbox = await _syncService.GetOutboxEventsAsync();
        var pending = outbox.Count(e => e.Status == "Pending");
        SyncFreshness = pending == 0 ? "Up to date" : $"{pending} pending";
        BranchSummary = $"{branches.Count} branch(es) configured";
    }
}
