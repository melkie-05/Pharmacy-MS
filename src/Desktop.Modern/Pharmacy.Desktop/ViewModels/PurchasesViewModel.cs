using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Security;
using Pharmacy.Contracts.Catalogue;
using Pharmacy.Contracts.Purchasing;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class EditablePoLine : ObservableObject
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;

    [ObservableProperty] private decimal _quantity = 1;
    [ObservableProperty] private decimal _unitCost;
    [ObservableProperty] private decimal _taxRate;

    public decimal LineTotal => decimal.Round(Quantity * UnitCost * (1 + TaxRate), 2);
}

public sealed partial class EditableReceiveLine : ObservableObject
{
    public Guid PurchaseOrderLineId { get; init; }
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public decimal RemainingQuantity { get; init; }

    [ObservableProperty] private string _batchNumber = string.Empty;
    [ObservableProperty] private DateTime? _expiryDate = DateTime.UtcNow.AddYears(2);
    [ObservableProperty] private decimal _receivedQuantity;
    [ObservableProperty] private decimal _acceptedQuantity;
    [ObservableProperty] private decimal _rejectedQuantity;
    [ObservableProperty] private decimal _unitCost;
}

public sealed partial class PurchasesViewModel : ViewModelBase
{
    private readonly IPurchasingService _purchasingService;
    private readonly ISupplierService _supplierService;
    private readonly IProductService _productService;
    private readonly IOrganizationService _organizationService;
    private readonly IUserSession _userSession;
    private readonly IDialogService _dialogService;
    private readonly IDocumentPrintService _printService;

    [ObservableProperty] private int _selectedTabIndex;
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _selectedStatusFilter = "All";
    [ObservableProperty] private PurchaseOrderSummaryDto? _selectedOrder;

    // New PO Form
    [ObservableProperty] private bool _isCreatingPo;
    [ObservableProperty] private Supplier? _newPoSupplier;
    [ObservableProperty] private Warehouse? _newPoWarehouse;
    [ObservableProperty] private DateTime? _newPoExpectedDate = DateTime.UtcNow.AddDays(7);
    [ObservableProperty] private string _newPoNotes = string.Empty;
    [ObservableProperty] private ProductSummaryDto? _selectedProductToAdd;
    [ObservableProperty] private string _addQty = "10";
    [ObservableProperty] private string _addUnitCost = "0.00";
    [ObservableProperty] private string _newPoTotalDisplay = "0.00 ETB";

    // Goods Receiving
    [ObservableProperty] private PurchaseOrderSummaryDto? _receivingOrder;
    [ObservableProperty] private string _supplierInvoiceNumber = string.Empty;
    [ObservableProperty] private string _receivingNotes = string.Empty;

    public ObservableCollection<PurchaseOrderSummaryDto> PurchaseOrders { get; } = new();
    public ObservableCollection<PurchaseOrderSummaryDto> ReceivableOrders { get; } = new();
    public ObservableCollection<Supplier> Suppliers { get; } = new();
    public ObservableCollection<Warehouse> Warehouses { get; } = new();
    public ObservableCollection<ProductSummaryDto> Products { get; } = new();
    public ObservableCollection<EditablePoLine> NewPoLines { get; } = new();
    public ObservableCollection<EditableReceiveLine> ReceiveLines { get; } = new();
    public ObservableCollection<GoodsReceipt> GoodsReceipts { get; } = new();
    public ObservableCollection<string> StatusFilters { get; } = new()
    {
        "All", "Draft", "Submitted", "Approved", "PartiallyReceived", "Received", "Cancelled"
    };

    public bool CanCreatePo => _userSession.HasPermission(PermissionKeys.PurchaseOrderCreate);
    public bool CanApprovePo => _userSession.HasPermission(PermissionKeys.PurchaseOrderApprove);
    public bool CanReceive => _userSession.HasPermission(PermissionKeys.InventoryReceive);

    public PurchasesViewModel(
        IPurchasingService purchasingService,
        ISupplierService supplierService,
        IProductService productService,
        IOrganizationService organizationService,
        IUserSession userSession,
        IDialogService dialogService,
        IDocumentPrintService printService)
    {
        _purchasingService = purchasingService;
        _supplierService = supplierService;
        _productService = productService;
        _organizationService = organizationService;
        _userSession = userSession;
        _dialogService = dialogService;
        _printService = printService;
    }

    public override async Task InitializeAsync()
    {
        var suppliers = await _supplierService.GetSuppliersAsync();
        Suppliers.Clear();
        foreach (var s in suppliers.Where(x => x.Status == "Active")) Suppliers.Add(s);

        var warehouses = await _organizationService.GetWarehousesAsync();
        Warehouses.Clear();
        foreach (var w in warehouses) Warehouses.Add(w);

        var products = await _productService.GetProductsAsync(statusFilter: "Active");
        Products.Clear();
        foreach (var p in products) Products.Add(p);

        await LoadOrdersAsync();
        await LoadReceiptsAsync();
    }

    [RelayCommand]
    private async Task LoadOrdersAsync()
    {
        var orders = await _purchasingService.GetPurchaseOrdersAsync(SelectedStatusFilter, SearchQuery);
        PurchaseOrders.Clear();
        ReceivableOrders.Clear();

        foreach (var po in orders)
        {
            PurchaseOrders.Add(po);
            if (po.Status == "Approved" || po.Status == "PartiallyReceived")
            {
                ReceivableOrders.Add(po);
            }
        }
    }

    private async Task LoadReceiptsAsync()
    {
        var receipts = await _purchasingService.GetGoodsReceiptsAsync();
        GoodsReceipts.Clear();
        foreach (var r in receipts) GoodsReceipts.Add(r);
    }

    [RelayCommand]
    private void BeginNewPo()
    {
        if (!CanCreatePo)
        {
            _dialogService.ShowError("Access Denied", "You do not have permission to create purchase orders.");
            return;
        }

        NewPoSupplier = Suppliers.FirstOrDefault();
        NewPoWarehouse = Warehouses.FirstOrDefault(w => w.IsDefault) ?? Warehouses.FirstOrDefault();
        NewPoExpectedDate = DateTime.UtcNow.AddDays(7);
        NewPoNotes = string.Empty;
        NewPoLines.Clear();
        NewPoTotalDisplay = "0.00 ETB";
        SelectedProductToAdd = Products.FirstOrDefault();
        IsCreatingPo = true;
    }

    partial void OnSelectedProductToAddChanged(ProductSummaryDto? value)
    {
        if (value is not null)
        {
            AddUnitCost = value.CostPrice.ToString("0.00");
        }
    }

    [RelayCommand]
    private void AddPoLine()
    {
        if (SelectedProductToAdd is null) return;
        if (!decimal.TryParse(AddQty, out var qty) || qty <= 0 || !decimal.TryParse(AddUnitCost, out var cost) || cost < 0)
        {
            _dialogService.ShowError("Invalid Line", "Enter a valid quantity (> 0) and unit cost (>= 0).");
            return;
        }

        NewPoLines.Add(new EditablePoLine
        {
            ProductId = SelectedProductToAdd.Id,
            ProductName = SelectedProductToAdd.Name,
            Sku = SelectedProductToAdd.Sku,
            Quantity = qty,
            UnitCost = cost,
            TaxRate = 0m
        });

        NewPoTotalDisplay = $"{NewPoLines.Sum(l => l.LineTotal):N2} ETB";
    }

    [RelayCommand]
    private void CancelNewPo() => IsCreatingPo = false;

    [RelayCommand]
    private async Task SaveNewPoAsync()
    {
        if (NewPoSupplier is null || NewPoWarehouse is null)
        {
            _dialogService.ShowError("Validation Error", "Please select both a Supplier and a Warehouse.");
            return;
        }

        var branches = await _organizationService.GetBranchesAsync();
        var branchId = NewPoWarehouse.BranchId != Guid.Empty ? NewPoWarehouse.BranchId : branches.FirstOrDefault()?.Id ?? Guid.Empty;

        var request = new CreatePurchaseOrderRequest
        {
            SupplierId = NewPoSupplier.Id,
            BranchId = branchId,
            WarehouseId = NewPoWarehouse.Id,
            ExpectedDateUtc = NewPoExpectedDate?.ToUniversalTime(),
            Notes = NewPoNotes,
            Lines = NewPoLines.Select(l => new PurchaseOrderLineRequest
            {
                ProductId = l.ProductId,
                OrderedQuantity = l.Quantity,
                UnitCost = l.UnitCost,
                TaxRate = l.TaxRate
            }).ToList()
        };

        var (succeeded, error, _) = await _purchasingService.CreatePurchaseOrderAsync(request);
        if (!succeeded)
        {
            _dialogService.ShowError("Purchase Order Error", error);
            return;
        }

        IsCreatingPo = false;
        await LoadOrdersAsync();
    }

    [RelayCommand]
    private async Task SubmitPoAsync(PurchaseOrderSummaryDto? po)
    {
        if (po is null || !CanCreatePo) return;
        var (ok, err) = await _purchasingService.SubmitPurchaseOrderAsync(po.Id);
        if (!ok) { _dialogService.ShowError("Submit Failed", err); return; }
        await LoadOrdersAsync();
    }

    [RelayCommand]
    private async Task ApprovePoAsync(PurchaseOrderSummaryDto? po)
    {
        if (po is null || !CanApprovePo)
        {
            _dialogService.ShowError("Access Denied", "You do not have permission to approve purchase orders.");
            return;
        }

        var (ok, err) = await _purchasingService.ApprovePurchaseOrderAsync(po.Id);
        if (!ok) { _dialogService.ShowError("Approval Failed", err); return; }
        await LoadOrdersAsync();
    }

    [RelayCommand]
    private async Task CancelPoAsync(PurchaseOrderSummaryDto? po)
    {
        if (po is null || !CanCreatePo) return;
        if (!_dialogService.Confirm("Cancel Purchase Order", $"Cancel PO '{po.OrderNumber}'?", "Cancel PO", isDestructive: true)) return;

        var (ok, err) = await _purchasingService.CancelPurchaseOrderAsync(po.Id, $"Cancelled by {_userSession.CurrentUser.Username}");
        if (!ok) { _dialogService.ShowError("Cancel Failed", err); return; }
        await LoadOrdersAsync();
    }

    [RelayCommand]
    private async Task PrintPoAsync(PurchaseOrderSummaryDto? po)
    {
        if (po is null) return;
        var fullPo = await _purchasingService.GetPurchaseOrderByIdAsync(po.Id);
        var org = await _organizationService.GetOrganizationAsync();
        if (fullPo is not null)
        {
            _printService.ShowPrintPreview(_printService.BuildPurchaseOrderDocument(fullPo, org));
        }
    }

    [RelayCommand]
    private void OpenReceiveForPo(PurchaseOrderSummaryDto? po)
    {
        if (po is null) return;
        ReceivingOrder = ReceivableOrders.FirstOrDefault(r => r.Id == po.Id) ?? po;
        SelectedTabIndex = 1;
    }

    partial void OnReceivingOrderChanged(PurchaseOrderSummaryDto? value)
    {
        if (value is not null)
        {
            _ = LoadReceivingLinesAsync(value.Id);
        }
        else
        {
            ReceiveLines.Clear();
        }
    }

    private async Task LoadReceivingLinesAsync(Guid orderId)
    {
        var po = await _purchasingService.GetPurchaseOrderByIdAsync(orderId);
        ReceiveLines.Clear();
        if (po is null) return;

        foreach (var line in po.Lines)
        {
            var remaining = Math.Max(0m, line.OrderedQuantity - line.ReceivedQuantity);
            if (remaining <= 0) continue;

            ReceiveLines.Add(new EditableReceiveLine
            {
                PurchaseOrderLineId = line.Id,
                ProductId = line.ProductId,
                ProductName = line.Product.Name,
                RemainingQuantity = remaining,
                BatchNumber = $"B-{DateTime.UtcNow:yyMMdd}",
                ExpiryDate = DateTime.UtcNow.AddYears(2),
                ReceivedQuantity = remaining,
                AcceptedQuantity = remaining,
                RejectedQuantity = 0m,
                UnitCost = line.UnitCost
            });
        }
    }

    [RelayCommand]
    private async Task PostGoodsReceiptAsync()
    {
        if (ReceivingOrder is null)
        {
            _dialogService.ShowError("Select PO", "Please select an approved Purchase Order to receive.");
            return;
        }

        if (!CanReceive)
        {
            _dialogService.ShowError("Access Denied", "You do not have permission to receive goods.");
            return;
        }

        var request = new ReceiveGoodsRequest
        {
            PurchaseOrderId = ReceivingOrder.Id,
            SupplierInvoiceNumber = SupplierInvoiceNumber,
            Notes = ReceivingNotes,
            Lines = ReceiveLines.Select(l => new ReceiveGoodsLineRequest
            {
                PurchaseOrderLineId = l.PurchaseOrderLineId,
                ProductId = l.ProductId,
                BatchNumber = l.BatchNumber,
                ExpiryDateUtc = l.ExpiryDate?.ToUniversalTime(),
                ReceivedQuantity = l.ReceivedQuantity,
                AcceptedQuantity = l.AcceptedQuantity,
                RejectedQuantity = l.RejectedQuantity,
                UnitCost = l.UnitCost,
                TaxAmount = 0m
            }).ToList()
        };

        var (ok, err, _) = await _purchasingService.ReceiveGoodsAsync(request);
        if (!ok)
        {
            _dialogService.ShowError("Receiving Error", err);
            return;
        }

        SupplierInvoiceNumber = string.Empty;
        ReceivingNotes = string.Empty;
        ReceiveLines.Clear();
        ReceivingOrder = null;

        _dialogService.ShowInfo("Goods Received", "Goods receipt posted. Batch stock balances and supplier balance updated.");
        await LoadOrdersAsync();
        await LoadReceiptsAsync();
        SelectedTabIndex = 2;
    }
}
