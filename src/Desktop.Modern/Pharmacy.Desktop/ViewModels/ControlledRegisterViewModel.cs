using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Catalogue;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class ControlledRegisterViewModel : ViewModelBase
{
    private readonly IPrescriptionService _prescriptionService;
    private readonly IProductService _productService;
    private readonly IInventoryService _inventoryService;
    private readonly IOrganizationService _organizationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _totalEntriesDisplay = "0";
    [ObservableProperty] private string _controlledProductsDisplay = "0";

    // New Controlled Register Entry Form
    [ObservableProperty] private ProductSummaryDto? _selectedProduct;
    [ObservableProperty] private StockBalanceDto? _selectedBatch;
    [ObservableProperty] private string _entryType = "Dispense";
    [ObservableProperty] private string _quantityChange = "-1";
    [ObservableProperty] private string _referenceDocument = string.Empty;
    [ObservableProperty] private string _patientOrRecipient = string.Empty;
    [ObservableProperty] private string _prescriberName = string.Empty;
    [ObservableProperty] private string _notes = string.Empty;

    public ObservableCollection<ControlledMedicineRegisterEntry> Entries { get; } = new();
    public ObservableCollection<ProductSummaryDto> ControlledProducts { get; } = new();
    public ObservableCollection<StockBalanceDto> ProductBatches { get; } = new();
    public ObservableCollection<string> EntryTypes { get; } = new() { "Dispense", "Receipt", "Return", "Loss/Breakage", "Destruction", "Adjustment" };

    public ControlledRegisterViewModel(
        IPrescriptionService prescriptionService,
        IProductService productService,
        IInventoryService inventoryService,
        IOrganizationService organizationService,
        IDialogService dialogService)
    {
        _prescriptionService = prescriptionService;
        _productService = productService;
        _inventoryService = inventoryService;
        _organizationService = organizationService;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        var products = await _productService.GetProductsAsync(statusFilter: "Active");
        ControlledProducts.Clear();
        foreach (var p in products.Where(x => x.IsControlled || x.PrescriptionClass == "Controlled"))
        {
            ControlledProducts.Add(p);
        }

        ControlledProductsDisplay = ControlledProducts.Count.ToString();
        if (ControlledProducts.Count > 0) SelectedProduct = ControlledProducts[0];

        await LoadRegisterAsync();
    }

    partial void OnSelectedProductChanged(ProductSummaryDto? value)
    {
        if (value is not null) _ = LoadBatchesForProductAsync(value.Sku);
    }

    private async Task LoadBatchesForProductAsync(string sku)
    {
        var balances = await _inventoryService.GetStockBalancesAsync(search: sku);
        ProductBatches.Clear();
        foreach (var b in balances) ProductBatches.Add(b);
        if (ProductBatches.Count > 0) SelectedBatch = ProductBatches[0];
    }

    [RelayCommand]
    private async Task LoadRegisterAsync()
    {
        var list = await _prescriptionService.GetControlledRegisterAsync();
        Entries.Clear();
        foreach (var e in list)
        {
            if (string.IsNullOrWhiteSpace(SearchQuery) ||
                e.ReferenceDocument.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) ||
                (e.Product?.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) ?? false) ||
                e.PatientOrRecipient.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase))
            {
                Entries.Add(e);
            }
        }
        TotalEntriesDisplay = Entries.Count.ToString();
    }

    [RelayCommand]
    private async Task RecordEntryAsync()
    {
        if (SelectedProduct is null || SelectedBatch is null)
        {
            _dialogService.ShowError("Selection Required", "Select a controlled medicine and batch.");
            return;
        }

        if (!decimal.TryParse(QuantityChange, out var qty) || qty == 0)
        {
            _dialogService.ShowError("Invalid Quantity", "Enter a non-zero quantity change.");
            return;
        }

        var branches = await _organizationService.GetBranchesAsync();
        var branchId = branches.FirstOrDefault()?.Id ?? Guid.Empty;

        var (ok, err) = await _prescriptionService.RecordControlledEntryAsync(
            branchId,
            SelectedProduct.Id,
            SelectedBatch.BatchId,
            EntryType,
            qty,
            ReferenceDocument,
            PatientOrRecipient,
            PrescriberName,
            Notes);

        if (!ok) { _dialogService.ShowError("Register Error", err); return; }

        ReferenceDocument = string.Empty;
        PatientOrRecipient = string.Empty;
        PrescriberName = string.Empty;
        Notes = string.Empty;
        _dialogService.ShowInfo("Recorded", "Controlled substance register entry posted and audited.");
        await LoadRegisterAsync();
    }
}
