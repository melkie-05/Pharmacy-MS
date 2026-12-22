using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Security;
using Pharmacy.Contracts.Pos;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class PosCartItem : ObservableObject
{
    public Guid ProductId { get; init; }
    public string Sku { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Strength { get; init; } = string.Empty;
    public Guid? BatchId { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public DateTime? BatchExpiry { get; init; }
    public string TaxCode { get; init; } = "Exempt";
    public decimal TaxRate { get; init; }
    public bool IsTaxInclusive { get; init; }
    public bool IsControlled { get; init; }
    public string GenericName { get; init; } = string.Empty;

    [ObservableProperty] private decimal _quantity = 1;
    [ObservableProperty] private decimal _unitPrice;
    [ObservableProperty] private decimal _discountAmount;

    public string BatchDisplay => string.IsNullOrWhiteSpace(BatchNumber) ? "Auto FEFO" : BatchNumber;
    public string ExpiryDisplay => BatchExpiry.HasValue ? $"{BatchExpiry.Value:MM/yyyy}" : "N/A";
    public string VatDisplay => TaxRate > 0 ? $"{TaxRate * 100:0}%" : "Exempt";
    public string SubtitleDisplay => string.IsNullOrWhiteSpace(GenericName) ? Sku : $"{Strength} • {GenericName}";

    public decimal LineTotal => Math.Max(0m, decimal.Round(Quantity * UnitPrice - DiscountAmount, 2));

    partial void OnQuantityChanged(decimal value) => OnPropertyChanged(nameof(LineTotal));
    partial void OnDiscountAmountChanged(decimal value) => OnPropertyChanged(nameof(LineTotal));
}

public sealed class HeldSaleSnapshot
{
    public string Label { get; init; } = string.Empty;
    public List<PosCartItem> Items { get; init; } = new();
    public Customer? Customer { get; init; }
}

public sealed partial class PosViewModel : ViewModelBase
{
    private readonly IPosService _posService;
    private readonly IOrganizationService _organizationService;
    private readonly ICustomerService _customerService;
    private readonly ICashService _cashService;
    private readonly IUserSession _userSession;
    private readonly IDialogService _dialogService;
    private readonly IDocumentPrintService _printService;

    private Guid _branchId;
    private Guid _warehouseId;
    private Guid _registerId;
    private Guid? _activeShiftId;

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private bool _isSearchPickerOpen;
    [ObservableProperty] private string _activeOrderLabel = $"Active Order #POS-{DateTime.Now:yyyy-MMdd-HHmm}";
    [ObservableProperty] private string _cashierDisplay = string.Empty;
    [ObservableProperty] private string _registerDisplay = string.Empty;
    [ObservableProperty] private string _shiftStatusDisplay = "Shift: Checking...";

    [ObservableProperty] private Customer? _selectedCustomer;
    [ObservableProperty] private string _paymentMethod = "Cash";
    [ObservableProperty] private string _amountReceived = "0.00";
    [ObservableProperty] private string _paymentReference = string.Empty;
    [ObservableProperty] private decimal _subtotal;
    [ObservableProperty] private decimal _discountTotal;
    [ObservableProperty] private decimal _taxTotal;
    [ObservableProperty] private decimal _grandTotal;
    [ObservableProperty] private decimal _changeDue;
    [ObservableProperty] private string _statusBanner = string.Empty;
    [ObservableProperty] private Guid? _lastCompletedSaleId;

    public bool IsCashSelected => PaymentMethod == "Cash";
    public bool IsCardSelected => PaymentMethod == "Card";
    public bool IsMobileSelected => PaymentMethod == "Telebirr";
    public bool IsCreditSelected => PaymentMethod == "BankTransfer";

    partial void OnPaymentMethodChanged(string value)
    {
        OnPropertyChanged(nameof(IsCashSelected));
        OnPropertyChanged(nameof(IsCardSelected));
        OnPropertyChanged(nameof(IsMobileSelected));
        OnPropertyChanged(nameof(IsCreditSelected));
    }

    public ObservableCollection<PosProductLookupDto> SearchResults { get; } = new();
    public ObservableCollection<PosCartItem> CartItems { get; } = new();
    public ObservableCollection<Customer> Customers { get; } = new();
    public ObservableCollection<HeldSaleSnapshot> HeldSales { get; } = new();
    public ObservableCollection<string> PaymentMethods { get; } = new() { "Cash", "Telebirr", "Chapa", "BankTransfer", "Card" };

    public bool CanOverrideDiscount => _userSession.HasPermission(PermissionKeys.PosDiscountOverride);

    public PosViewModel(
        IPosService posService,
        IOrganizationService organizationService,
        ICustomerService customerService,
        ICashService cashService,
        IUserSession userSession,
        IDialogService dialogService,
        IDocumentPrintService printService)
    {
        _posService = posService;
        _organizationService = organizationService;
        _customerService = customerService;
        _cashService = cashService;
        _userSession = userSession;
        _dialogService = dialogService;
        _printService = printService;
    }

    public override async Task InitializeAsync()
    {
        CashierDisplay = _userSession.IsAuthenticated ? _userSession.CurrentUser.FullName : "Cashier";

        var branches = await _organizationService.GetBranchesAsync();
        if (branches.Count > 0) _branchId = branches[0].Id;

        var warehouses = await _organizationService.GetWarehousesAsync(_branchId);
        var defaultWh = warehouses.FirstOrDefault(w => w.IsDefault) ?? warehouses.FirstOrDefault();
        if (defaultWh is not null) _warehouseId = defaultWh.Id;

        var registers = await _organizationService.GetCashRegistersAsync(_branchId);
        var reg = registers.FirstOrDefault();
        if (reg is not null)
        {
            _registerId = reg.Id;
            RegisterDisplay = reg.Name;
            var shift = await _cashService.GetActiveShiftAsync(_registerId);
            _activeShiftId = shift?.Id;
            ShiftStatusDisplay = shift is not null ? $"Shift Open ({shift.ShiftNumber})" : "No Open Shift";
        }

        var custs = await _customerService.GetCustomersAsync();
        Customers.Clear();
        Customers.Add(new Customer { Id = Guid.Empty, FullName = "Walk-in Customer" });
        foreach (var c in custs) Customers.Add(c);
        SelectedCustomer = Customers[0];

        await SearchProductsAsync();
    }

    [RelayCommand]
    private void SelectPaymentMethod(string? method)
    {
        if (!string.IsNullOrWhiteSpace(method))
        {
            PaymentMethod = method;
        }
    }

    [RelayCommand]
    private void ToggleSearchPicker()
    {
        IsSearchPickerOpen = !IsSearchPickerOpen;
    }

    [RelayCommand]
    private async Task PrintLastInvoiceAsync()
    {
        if (!LastCompletedSaleId.HasValue)
        {
            _dialogService.ShowInfo("Print Invoice", "Complete a sale first or open Sales & Returns to reprint any invoice.");
            return;
        }

        var fullSale = await _posService.GetSaleByIdAsync(LastCompletedSaleId.Value);
        var org = await _organizationService.GetOrganizationAsync();
        if (fullSale is not null)
        {
            _printService.ShowPrintPreview(_printService.BuildSaleInvoice(fullSale, org));
        }
    }

    [RelayCommand]
    private async Task SearchProductsAsync()
    {
        var results = await _posService.SearchProductsForPosAsync(SearchQuery, _warehouseId);
        SearchResults.Clear();
        foreach (var r in results) SearchResults.Add(r);

        // If exact barcode/SKU match on Enter, auto-add immediately without opening picker
        if (!string.IsNullOrWhiteSpace(SearchQuery) &&
            results.Count == 1 &&
            (string.Equals(results[0].Barcode, SearchQuery.Trim(), StringComparison.OrdinalIgnoreCase) ||
             string.Equals(results[0].Sku, SearchQuery.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            AddToCart(results[0]);
            SearchQuery = string.Empty;
            IsSearchPickerOpen = false;
            return;
        }

        IsSearchPickerOpen = results.Count > 0;
    }

    partial void OnSearchQueryChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            IsSearchPickerOpen = false;
        }
        else
        {
            _ = SearchProductsAsync();
        }
    }

    [RelayCommand]
    private void AddToCart(PosProductLookupDto? product)
    {
        if (product is null) return;

        if (product.IsControlled && !_userSession.HasPermission(PermissionKeys.ControlledDispense))
        {
            _dialogService.ShowError("Restricted Medicine", $"'{product.Name}' is a controlled medicine. Pharmacist authorization is required.");
            return;
        }

        if (product.AvailableStock <= 0)
        {
            _dialogService.ShowError("Out of Stock", $"No eligible non-expired stock available for '{product.Name}'.");
            return;
        }

        var existing = CartItems.FirstOrDefault(c => c.ProductId == product.ProductId);
        if (existing is not null)
        {
            if (existing.Quantity + 1 > product.AvailableStock)
            {
                _dialogService.ShowError("Stock Limit", $"Only {product.AvailableStock:0.##} units available.");
                return;
            }
            existing.Quantity += 1;
        }
        else
        {
            var item = new PosCartItem
            {
                ProductId = product.ProductId,
                Sku = product.Sku,
                Name = product.Name,
                GenericName = product.GenericName,
                Strength = product.Strength,
                BatchId = product.SuggestedBatchId,
                BatchNumber = product.SuggestedBatchNumber,
                BatchExpiry = product.SuggestedBatchExpiry,
                TaxCode = product.TaxCode,
                TaxRate = product.TaxRate,
                IsTaxInclusive = product.IsTaxInclusive,
                IsControlled = product.IsControlled,
                Quantity = 1,
                UnitPrice = product.RetailPrice
            };
            item.PropertyChanged += (_, _) => RecalculateTotals();
            CartItems.Add(item);
        }

        IsSearchPickerOpen = false;
        SearchQuery = string.Empty;
        RecalculateTotals();
    }

    [RelayCommand]
    private void IncrementCartItem(PosCartItem? item)
    {
        if (item is null) return;
        item.Quantity += 1;
        RecalculateTotals();
    }

    [RelayCommand]
    private void DecrementCartItem(PosCartItem? item)
    {
        if (item is null) return;
        if (item.Quantity > 1)
        {
            item.Quantity -= 1;
        }
        else
        {
            CartItems.Remove(item);
        }
        RecalculateTotals();
    }

    [RelayCommand]
    private void SetQuickCash(string? amountStr)
    {
        if (decimal.TryParse(amountStr, out var amt))
        {
            PaymentMethod = "Cash";
            AmountReceived = amt.ToString("0.00");
        }
    }

    [RelayCommand]
    private void RemoveCartItem(PosCartItem? item)
    {
        if (item is null) return;
        CartItems.Remove(item);
        RecalculateTotals();
    }

    [RelayCommand]
    private void ClearCart()
    {
        CartItems.Clear();
        RecalculateTotals();
    }

    [RelayCommand]
    private void HoldSale()
    {
        if (CartItems.Count == 0) return;

        HeldSales.Add(new HeldSaleSnapshot
        {
            Label = $"Held {DateTime.Now:HH:mm:ss} ({CartItems.Count} items)",
            Items = CartItems.ToList(),
            Customer = SelectedCustomer
        });

        CartItems.Clear();
        RecalculateTotals();
        StatusBanner = "Sale placed on hold.";
    }

    [RelayCommand]
    private void ResumeHeldSale()
    {
        var last = HeldSales.LastOrDefault();
        if (last is null) return;

        HeldSales.Remove(last);
        CartItems.Clear();
        foreach (var item in last.Items)
        {
            item.PropertyChanged += (_, _) => RecalculateTotals();
            CartItems.Add(item);
        }
        SelectedCustomer = last.Customer ?? Customers.FirstOrDefault();
        RecalculateTotals();
    }

    partial void OnAmountReceivedChanged(string value) => RecalculateChange();

    private void RecalculateTotals()
    {
        decimal sub = 0m;
        decimal disc = 0m;
        decimal tax = 0m;
        decimal grand = 0m;

        foreach (var item in CartItems)
        {
            var net = item.LineTotal;
            disc += item.DiscountAmount;
            grand += net;

            if (item.IsTaxInclusive && item.TaxRate > 0)
            {
                var baseAmt = decimal.Round(net / (1m + item.TaxRate), 2);
                sub += baseAmt;
                tax += net - baseAmt;
            }
            else if (item.TaxRate > 0)
            {
                var t = decimal.Round(net * item.TaxRate, 2);
                sub += net;
                tax += t;
                grand += t;
            }
            else
            {
                sub += net;
            }
        }

        Subtotal = sub;
        DiscountTotal = disc;
        TaxTotal = tax;
        GrandTotal = grand;
        AmountReceived = GrandTotal.ToString("0.00");
        RecalculateChange();
    }

    private void RecalculateChange()
    {
        if (decimal.TryParse(AmountReceived, out var paid))
        {
            ChangeDue = Math.Max(0m, paid - GrandTotal);
        }
        else
        {
            ChangeDue = 0m;
        }
    }

    [RelayCommand]
    private async Task CompleteSaleAsync()
    {
        if (CartItems.Count == 0)
        {
            _dialogService.ShowError("Empty Cart", "Scan or add at least one product.");
            return;
        }

        if (!decimal.TryParse(AmountReceived, out var paid) || paid < GrandTotal)
        {
            _dialogService.ShowError("Payment Required", $"Amount received must be at least {GrandTotal:N2} ETB.");
            return;
        }

        var request = new CompleteSaleRequest
        {
            ClientTransactionId = Guid.NewGuid(),
            BranchId = _branchId,
            WarehouseId = _warehouseId,
            RegisterId = _registerId,
            CashShiftId = _activeShiftId,
            CustomerId = SelectedCustomer?.Id == Guid.Empty ? null : SelectedCustomer?.Id,
            CurrencyCode = "ETB",
            Lines = CartItems.Select(c => new SaleLineRequest
            {
                ProductId = c.ProductId,
                BatchId = c.BatchId,
                Quantity = c.Quantity,
                UnitPrice = c.UnitPrice,
                DiscountAmount = CanOverrideDiscount ? c.DiscountAmount : 0m
            }).ToList(),
            Payments = new[]
            {
                new SalePaymentRequest
                {
                    PaymentMethod = PaymentMethod,
                    Amount = paid,
                    ReferenceNumber = PaymentReference
                }
            }
        };

        var result = await _posService.CompleteSaleAsync(request);
        if (!result.Succeeded)
        {
            _dialogService.ShowError("Sale Failed", result.Error);
            return;
        }

        StatusBanner = $"Sale {result.InvoiceNumber} completed! Total: {result.GrandTotal:N2} ETB | Change: {result.ChangeDue:N2} ETB";
        LastCompletedSaleId = result.SaleId;

        if (result.SaleId.HasValue)
        {
            var fullSale = await _posService.GetSaleByIdAsync(result.SaleId.Value);
            var org = await _organizationService.GetOrganizationAsync();
            if (fullSale is not null)
            {
                _printService.ShowPrintPreview(_printService.BuildSaleInvoice(fullSale, org));
            }
        }

        CartItems.Clear();
        PaymentReference = string.Empty;
        RecalculateTotals();
        await SearchProductsAsync();
    }
}
