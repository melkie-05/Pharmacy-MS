using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Security;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class EditableCountLine : ObservableObject
{
    public Guid LineId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string BatchNumber { get; init; } = string.Empty;
    public decimal SystemQuantity { get; init; }
    public bool IsBlind { get; init; }

    [ObservableProperty] private decimal _countedQuantity;
}

public sealed partial class InventoryViewModel : ViewModelBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IOrganizationService _organizationService;
    private readonly IUserSession _userSession;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private int _selectedTabIndex;
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private Warehouse? _selectedWarehouse;
    [ObservableProperty] private string _selectedExpiryFilter = "All";
    [ObservableProperty] private StockBalanceDto? _selectedBalance;

    // Valuation KPIs (Blueprint 05)
    [ObservableProperty] private string _totalValuationDisplay = "0.00 ETB";
    [ObservableProperty] private string _activeSkusDisplay = "0";
    [ObservableProperty] private string _quarantinedCountDisplay = "0";
    [ObservableProperty] private string _lowStockCountDisplay = "0";

    // Adjustment inputs
    [ObservableProperty] private string _adjustmentDelta = "0";
    [ObservableProperty] private string _adjustmentType = "Correction";
    [ObservableProperty] private string _adjustmentReason = string.Empty;

    // Stock count
    [ObservableProperty] private bool _isBlindCount;
    [ObservableProperty] private string _countNotes = string.Empty;
    [ObservableProperty] private StockCount? _selectedStockCount;

    public ObservableCollection<StockBalanceDto> StockBalances { get; } = new();
    public ObservableCollection<StockMovementDto> StockMovements { get; } = new();
    public ObservableCollection<Warehouse> Warehouses { get; } = new();
    public ObservableCollection<StockCount> StockCounts { get; } = new();
    public ObservableCollection<EditableCountLine> ActiveCountLines { get; } = new();

    public ObservableCollection<string> ExpiryFilters { get; } = new() { "All", "LowStock", "NearExpiry30", "NearExpiry90", "Expired" };
    public ObservableCollection<string> AdjustmentTypes { get; } = new() { "Correction", "Damaged", "ExpiredWriteOff", "Found" };

    public bool CanAdjust => _userSession.HasPermission(PermissionKeys.InventoryAdjustApprove) || _userSession.HasPermission(PermissionKeys.InventoryAdjustRequest);

    public InventoryViewModel(
        IInventoryService inventoryService,
        IOrganizationService organizationService,
        IUserSession userSession,
        IDialogService dialogService)
    {
        _inventoryService = inventoryService;
        _organizationService = organizationService;
        _userSession = userSession;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        var warehouses = await _organizationService.GetWarehousesAsync();
        Warehouses.Clear();
        Warehouses.Add(new Warehouse { Id = Guid.Empty, Name = "All Warehouses" });
        foreach (var w in warehouses) Warehouses.Add(w);
        SelectedWarehouse = Warehouses[0];

        await LoadBalancesAsync();
        await LoadMovementsAsync();
        await LoadCountsAsync();
    }

    [RelayCommand]
    private async Task LoadBalancesAsync()
    {
        var whId = SelectedWarehouse?.Id == Guid.Empty ? null : SelectedWarehouse?.Id;
        var items = await _inventoryService.GetStockBalancesAsync(whId, SearchQuery, SelectedExpiryFilter);
        StockBalances.Clear();
        foreach (var item in items) StockBalances.Add(item);

        var totalVal = items.Sum(i => i.OnHandQuantity * i.UnitCost);
        TotalValuationDisplay = $"{totalVal:N2} ETB";
        ActiveSkusDisplay = items.Select(i => i.ProductId).Distinct().Count().ToString();
        QuarantinedCountDisplay = items.Count(i => i.BatchStatus != "Active").ToString();
        LowStockCountDisplay = items.Count(i => i.IsLowStock).ToString();
    }

    [RelayCommand]
    private async Task LoadMovementsAsync()
    {
        var moves = await _inventoryService.GetStockMovementsAsync();
        StockMovements.Clear();
        foreach (var m in moves) StockMovements.Add(m);
    }

    private async Task LoadCountsAsync()
    {
        var counts = await _inventoryService.GetStockCountsAsync();
        StockCounts.Clear();
        foreach (var c in counts) StockCounts.Add(c);
    }

    [RelayCommand]
    private void SelectForAdjust(StockBalanceDto? item)
    {
        if (item is null) return;
        SelectedBalance = item;
        SelectedTabIndex = 2; // Switch to Stock Adjustments tab
    }

    [RelayCommand]
    private async Task HoldBatchAsync(StockBalanceDto? item)
    {
        if (item is null) return;
        var newStatus = item.BatchStatus == "Active" ? "Quarantined" : "Active";
        var (ok, err) = await _inventoryService.UpdateBatchStatusAsync(item.BatchId, newStatus, $"Status changed to {newStatus} by {_userSession.CurrentUser.Username}");
        if (!ok) { _dialogService.ShowError("Error", err); return; }
        await LoadBalancesAsync();
    }

    [RelayCommand]
    private async Task PostAdjustmentAsync()
    {
        if (SelectedBalance is null)
        {
            _dialogService.ShowError("Select Batch", "Please select a stock balance row first.");
            return;
        }

        if (!decimal.TryParse(AdjustmentDelta, out var delta) || delta == 0)
        {
            _dialogService.ShowError("Invalid Quantity", "Enter a non-zero adjustment quantity (positive or negative).");
            return;
        }

        var (ok, err) = await _inventoryService.PostAdjustmentAsync(new PostStockAdjustmentRequest
        {
            BranchId = SelectedBalance.BranchId,
            WarehouseId = SelectedBalance.WarehouseId,
            ProductId = SelectedBalance.ProductId,
            BatchId = SelectedBalance.BatchId,
            QuantityDelta = delta,
            AdjustmentType = AdjustmentType,
            Reason = AdjustmentReason
        });

        if (!ok) { _dialogService.ShowError("Adjustment Failed", err); return; }

        AdjustmentDelta = "0";
        AdjustmentReason = string.Empty;
        _dialogService.ShowInfo("Adjusted", "Stock adjustment posted to ledger.");
        await LoadBalancesAsync();
        await LoadMovementsAsync();
    }

    [RelayCommand]
    private async Task StartStockCountAsync()
    {
        var warehouses = await _organizationService.GetWarehousesAsync();
        var targetWh = SelectedWarehouse is not null && SelectedWarehouse.Id != Guid.Empty
            ? SelectedWarehouse
            : warehouses.FirstOrDefault();

        if (targetWh is null) return;

        var (ok, err, _) = await _inventoryService.CreateStockCountAsync(targetWh.BranchId, targetWh.Id, IsBlindCount, CountNotes);
        if (!ok) { _dialogService.ShowError("Stock Count", err); return; }

        CountNotes = string.Empty;
        await LoadCountsAsync();
    }

    partial void OnSelectedStockCountChanged(StockCount? value)
    {
        ActiveCountLines.Clear();
        if (value is null) return;
        foreach (var l in value.Lines)
        {
            ActiveCountLines.Add(new EditableCountLine
            {
                LineId = l.Id,
                ProductName = l.Product?.Name ?? string.Empty,
                BatchNumber = l.Batch?.BatchNumber ?? string.Empty,
                SystemQuantity = l.SystemQuantity,
                IsBlind = value.IsBlindCount && value.Status == "Open",
                CountedQuantity = l.CountedQuantity
            });
        }
    }

    [RelayCommand]
    private async Task PostStockCountAsync()
    {
        if (SelectedStockCount is null) return;
        var dict = ActiveCountLines.ToDictionary(l => l.LineId, l => l.CountedQuantity);
        var (ok, err) = await _inventoryService.PostStockCountAsync(SelectedStockCount.Id, dict);
        if (!ok) { _dialogService.ShowError("Post Count Failed", err); return; }

        _dialogService.ShowInfo("Stock Count Posted", "Variances posted to stock movement ledger.");
        await LoadCountsAsync();
        await LoadBalancesAsync();
        await LoadMovementsAsync();
    }
}
