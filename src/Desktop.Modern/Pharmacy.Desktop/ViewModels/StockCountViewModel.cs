using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed class StockCountLineRow : ObservableObject
{
    public Guid LineId { get; init; }
    public Guid ProductId { get; init; }
    public Guid? BatchId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string BatchNumber { get; init; } = string.Empty;
    public DateTime? ExpiryDateUtc { get; init; }
    public decimal SystemQuantity { get; init; }
    private decimal _countedQuantity;
    public decimal CountedQuantity { get => _countedQuantity; set { SetProperty(ref _countedQuantity, value); OnPropertyChanged(nameof(Variance)); } }
    public decimal Variance => CountedQuantity - SystemQuantity;
}

public sealed partial class StockCountViewModel : ViewModelBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IOrganizationService _organizationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private Warehouse? _selectedWarehouse;
    [ObservableProperty] private string _sessionNotes = string.Empty;
    [ObservableProperty] private bool _isBlindCount;
    [ObservableProperty] private StockCount? _selectedSession;
    [ObservableProperty] private string _statusMessage = "Start a count session to snapshot expected quantities.";

    public ObservableCollection<Warehouse> Warehouses { get; } = new();
    public ObservableCollection<StockCount> Sessions { get; } = new();
    public ObservableCollection<StockCountLineRow> Lines { get; } = new();

    public StockCountViewModel(IInventoryService inventoryService, IOrganizationService organizationService, IDialogService dialogService)
    { _inventoryService = inventoryService; _organizationService = organizationService; _dialogService = dialogService; }

    public override async Task InitializeAsync()
    {
        var branches = await _organizationService.GetBranchesAsync();
        var branchId = branches.FirstOrDefault()?.Id ?? Guid.Empty;
        var warehouses = await _organizationService.GetWarehousesAsync(branchId);
        Warehouses.Clear(); foreach (var w in warehouses) Warehouses.Add(w);
        SelectedWarehouse = Warehouses.FirstOrDefault();
        await LoadSessionsAsync();
    }

    [RelayCommand]
    private async Task LoadSessionsAsync()
    {
        var items = await _inventoryService.GetStockCountsAsync();
        Sessions.Clear(); foreach (var s in items) Sessions.Add(s);
        SelectedSession ??= Sessions.FirstOrDefault();
        if (SelectedSession != null) LoadLinesFromSession(SelectedSession);
    }

    partial void OnSelectedSessionChanged(StockCount? value) { if (value != null) LoadLinesFromSession(value); }

    private void LoadLinesFromSession(StockCount session)
    {
        Lines.Clear();
        foreach (var l in session.Lines)
        {
            Lines.Add(new StockCountLineRow
            {
                LineId = l.Id,
                ProductId = l.ProductId,
                BatchId = l.BatchId,
                ProductName = l.Product?.Name ?? string.Empty,
                BatchNumber = l.Batch?.BatchNumber ?? string.Empty,
                ExpiryDateUtc = l.Batch?.ExpiryDateUtc,
                SystemQuantity = l.SystemQuantity,
                CountedQuantity = l.CountedQuantity
            });
        }
        StatusMessage = session.Status == "Posted" ? "This session is posted (read-only)." : "Enter counted quantities then post variances.";
    }

    [RelayCommand]
    private async Task StartSessionAsync()
    {
        if (SelectedWarehouse == null) { _dialogService.ShowError("Validation", "Select a warehouse."); return; }
        var branches = await _organizationService.GetBranchesAsync();
        var branchId = branches.FirstOrDefault()?.Id ?? Guid.Empty;
        var (ok, err, countId) = await _inventoryService.CreateStockCountAsync(branchId, SelectedWarehouse.Id, IsBlindCount, SessionNotes);
        if (!ok) { _dialogService.ShowError("Start Failed", err); return; }
        StatusMessage = $"Count session started (blind={IsBlindCount}).";
        await LoadSessionsAsync();
        SelectedSession = Sessions.FirstOrDefault(s => s.Id == countId) ?? SelectedSession;
    }

    [RelayCommand]
    private async Task PostSessionAsync()
    {
        if (SelectedSession == null) { _dialogService.ShowError("Validation", "Select a session."); return; }
        var dict = Lines.ToDictionary(l => l.LineId, l => l.CountedQuantity);
        var (ok, err) = await _inventoryService.PostStockCountAsync(SelectedSession.Id, dict);
        if (!ok) { _dialogService.ShowError("Post Failed", err); return; }
        StatusMessage = "Stock count posted and variances applied to ledger.";
        _dialogService.ShowInfo("Stock Count Posted", "Variances were posted with audit trail.");
        await LoadSessionsAsync();
    }
}
