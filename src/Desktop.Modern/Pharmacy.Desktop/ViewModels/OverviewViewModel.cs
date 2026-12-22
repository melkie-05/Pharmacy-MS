using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed class DailySalesBar
{
    public string DayLabel { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public double BarHeight { get; init; }
    public string AmountDisplay => $"{Amount:N0} ETB";
}

public sealed partial class OverviewViewModel : ViewModelBase
{
    private readonly IReportService _reportService;
    private readonly IInventoryService _inventoryService;
    private readonly IPosService _posService;
    private readonly IOrganizationService _organizationService;
    private readonly IUserSession _userSession;

    [ObservableProperty] private string _greeting = "Welcome back!";
    [ObservableProperty] private string _todaySalesDisplay = "0.00 ETB";
    [ObservableProperty] private string _grossMarginDisplay = "0.00 ETB";
    [ObservableProperty] private string _transactionsDisplay = "0";
    [ObservableProperty] private string _lowStockDisplay = "0";
    [ObservableProperty] private string _expiryAlertDisplay = "0";
    [ObservableProperty] private string _shiftCashDisplay = "0.00 ETB";
    [ObservableProperty] private string _shiftStatusDisplay = "Closed";
    [ObservableProperty] private string _syncQueueDisplay = "0 Pending";

    public ObservableCollection<DailySalesBar> SalesChartBars { get; } = new();
    public ObservableCollection<StockBalanceDto> ExpiryWatchlist { get; } = new();
    public ObservableCollection<Sale> RecentTransactions { get; } = new();

    public OverviewViewModel(
        IReportService reportService,
        IInventoryService inventoryService,
        IPosService posService,
        IOrganizationService organizationService,
        IUserSession userSession)
    {
        _reportService = reportService;
        _inventoryService = inventoryService;
        _posService = posService;
        _organizationService = organizationService;
        _userSession = userSession;
    }

    public override async Task InitializeAsync() => await RefreshAsync();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        var name = _userSession.IsAuthenticated ? _userSession.CurrentUser.FullName : "Administrator";
        Greeting = $"Good day, {name}!";

        var branches = await _organizationService.GetBranchesAsync();
        var branchId = branches.FirstOrDefault()?.Id ?? Guid.Empty;
        var warehouses = await _organizationService.GetWarehousesAsync(branchId);
        var warehouseId = warehouses.FirstOrDefault()?.Id ?? Guid.Empty;
        var registers = await _organizationService.GetCashRegistersAsync(branchId);
        var registerId = registers.FirstOrDefault()?.Id ?? Guid.Empty;

        var summary = await _reportService.GetDashboardSummaryAsync(warehouseId, registerId);
        TodaySalesDisplay = $"{summary.TodaySales:N2} ETB";
        GrossMarginDisplay = $"{summary.TodayGrossMarginEstimate:N2} ETB";
        TransactionsDisplay = summary.TodayTransactionCount.ToString();
        LowStockDisplay = summary.LowStockCount.ToString();
        ExpiryAlertDisplay = $"{summary.NearExpiryCount + summary.ExpiredStockCount}";
        ShiftCashDisplay = $"{summary.ActiveShiftExpectedCash:N2} ETB";
        ShiftStatusDisplay = $"Register Shift: {summary.ActiveShiftStatus}";
        SyncQueueDisplay = $"{summary.PendingSyncCount} Pending";

        var nearExpiry = await _inventoryService.GetStockBalancesAsync(warehouseId, expiryFilter: "NearExpiry90");
        ExpiryWatchlist.Clear();
        foreach (var item in nearExpiry.Take(6)) ExpiryWatchlist.Add(item);

        var from7 = DateTime.UtcNow.Date.AddDays(-6);
        var sales7 = await _posService.GetSalesAsync(fromUtc: from7, toUtc: DateTime.UtcNow.Date.AddDays(1));

        RecentTransactions.Clear();
        foreach (var s in sales7.Take(6)) RecentTransactions.Add(s);

        // Build 7-day Sales Overview bars from real SQLite data
        var dailyTotals = new List<(DateTime Date, decimal Total)>();
        for (var i = 0; i < 7; i++)
        {
            var d = from7.AddDays(i);
            var sum = sales7.Where(s => s.SoldAtUtc.Date == d && s.Status == "Completed").Sum(s => s.GrandTotal);
            dailyTotals.Add((d, sum));
        }

        var max = Math.Max(1m, dailyTotals.Max(x => x.Total));
        SalesChartBars.Clear();
        foreach (var (d, total) in dailyTotals)
        {
            SalesChartBars.Add(new DailySalesBar
            {
                DayLabel = d.ToString("MMM dd"),
                Amount = total,
                BarHeight = Math.Max(14, (double)(total / max) * 130.0)
            });
        }
    }
}
