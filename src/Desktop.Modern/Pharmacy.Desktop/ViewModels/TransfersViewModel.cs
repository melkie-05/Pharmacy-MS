using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class TransfersViewModel : ViewModelBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IOrganizationService _organizationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private Warehouse? _sourceWarehouse;
    [ObservableProperty] private Warehouse? _destinationWarehouse;
    [ObservableProperty] private StockBalanceDto? _selectedSourceBatch;
    [ObservableProperty] private string _transferQty = "10";
    [ObservableProperty] private string _notes = string.Empty;

    public ObservableCollection<StockTransfer> Transfers { get; } = new();
    public ObservableCollection<Warehouse> Warehouses { get; } = new();
    public ObservableCollection<StockBalanceDto> SourceBatches { get; } = new();

    public TransfersViewModel(
        IInventoryService inventoryService,
        IOrganizationService organizationService,
        IDialogService dialogService)
    {
        _inventoryService = inventoryService;
        _organizationService = organizationService;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        var warehouses = await _organizationService.GetWarehousesAsync();
        Warehouses.Clear();
        foreach (var w in warehouses) Warehouses.Add(w);

        if (Warehouses.Count > 0) SourceWarehouse = Warehouses[0];
        if (Warehouses.Count > 1) DestinationWarehouse = Warehouses[1];

        await LoadTransfersAsync();
    }

    partial void OnSourceWarehouseChanged(Warehouse? value)
    {
        if (value is not null) _ = LoadSourceBatchesAsync(value.Id);
    }

    private async Task LoadSourceBatchesAsync(Guid warehouseId)
    {
        var items = await _inventoryService.GetStockBalancesAsync(warehouseId);
        SourceBatches.Clear();
        foreach (var b in items.Where(x => x.AvailableQuantity > 0)) SourceBatches.Add(b);
    }

    [RelayCommand]
    private async Task LoadTransfersAsync()
    {
        var items = await _inventoryService.GetTransfersAsync();
        Transfers.Clear();
        foreach (var t in items) Transfers.Add(t);
    }

    [RelayCommand]
    private async Task CreateTransferAsync()
    {
        if (SourceWarehouse is null || DestinationWarehouse is null || SelectedSourceBatch is null)
        {
            _dialogService.ShowError("Validation", "Select source warehouse, destination warehouse, and a batch.");
            return;
        }

        if (!decimal.TryParse(TransferQty, out var qty) || qty <= 0)
        {
            _dialogService.ShowError("Validation", "Enter a positive transfer quantity.");
            return;
        }

        var (ok, err, _) = await _inventoryService.CreateTransferAsync(new CreateTransferRequest
        {
            SourceBranchId = SourceWarehouse.BranchId,
            SourceWarehouseId = SourceWarehouse.Id,
            DestinationBranchId = DestinationWarehouse.BranchId,
            DestinationWarehouseId = DestinationWarehouse.Id,
            Notes = Notes,
            Lines = new[]
            {
                new TransferLineRequest
                {
                    ProductId = SelectedSourceBatch.ProductId,
                    BatchId = SelectedSourceBatch.BatchId,
                    Quantity = qty
                }
            }
        });

        if (!ok) { _dialogService.ShowError("Transfer Error", err); return; }

        Notes = string.Empty;
        await LoadTransfersAsync();
    }

    [RelayCommand]
    private async Task DispatchAsync(StockTransfer? transfer)
    {
        if (transfer is null) return;
        var (ok, err) = await _inventoryService.DispatchTransferAsync(transfer.Id);
        if (!ok) { _dialogService.ShowError("Dispatch Failed", err); return; }
        await LoadTransfersAsync();
        if (SourceWarehouse is not null) await LoadSourceBatchesAsync(SourceWarehouse.Id);
    }

    [RelayCommand]
    private async Task ReceiveAsync(StockTransfer? transfer)
    {
        if (transfer is null) return;
        var (ok, err) = await _inventoryService.ReceiveTransferAsync(transfer.Id);
        if (!ok) { _dialogService.ShowError("Receive Failed", err); return; }
        await LoadTransfersAsync();
    }
}
