using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Desktop.Services;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class CentralInventoryViewModel : ViewModelBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IOrganizationService _organizationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _totalChainValuation = "0.00 ETB";
    [ObservableProperty] private string _branchCountDisplay = "1";
    [ObservableProperty] private string _lowOrStockoutCount = "0";
    [ObservableProperty] private string _expiryExposureCount = "0";

    public ObservableCollection<CentralInventoryRowDto> MatrixRows { get; } = new();

    public CentralInventoryViewModel(
        IInventoryService inventoryService,
        IOrganizationService organizationService,
        IDialogService dialogService)
    {
        _inventoryService = inventoryService;
        _organizationService = organizationService;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync() => await LoadMatrixAsync();

    [RelayCommand]
    private async Task LoadMatrixAsync()
    {
        var branches = await _organizationService.GetBranchesAsync();
        BranchCountDisplay = branches.Count.ToString();

        var rows = await _inventoryService.GetCentralInventoryMatrixAsync(SearchQuery);
        MatrixRows.Clear();
        foreach (var r in rows) MatrixRows.Add(r);

        TotalChainValuation = $"{rows.Sum(r => r.ValuationEtb):N2} ETB";
        LowOrStockoutCount = rows.Count(r => r.AvailableQuantity <= r.ReorderLevel).ToString();
        ExpiryExposureCount = rows.Sum(r => r.NearExpiryCount + r.ExpiredCount).ToString();
    }

    [RelayCommand]
    private void LaunchRebalance(CentralInventoryRowDto? row)
    {
        if (row is null) return;
        _dialogService.ShowInfo(
            "Branch Rebalance Ready",
            $"Product: {row.ProductName} ({row.Sku})\nLocation: {row.BranchName} / {row.WarehouseName}\nAvailable: {row.AvailableQuantity:N0}\n\nUse 'Stock Transfers' in the HQ & Multi-Branch sidebar group to dispatch replenishment between warehouses or branches.");
    }
}
