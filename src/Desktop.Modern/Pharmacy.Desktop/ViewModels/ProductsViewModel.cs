using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Security;
using Pharmacy.Contracts.Catalogue;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class ProductsViewModel : ViewModelBase
{
    private readonly IProductService _productService;
    private readonly IOrganizationService _organizationService;
    private readonly IAuditService _auditService;
    private readonly IUserSession _userSession;
    private readonly IDialogService _dialogService;

    // List Filters
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private ProductCategory? _selectedFilterCategory;
    [ObservableProperty] private string _selectedStatusFilter = "All";
    [ObservableProperty] private ProductSummaryDto? _selectedProduct;
    [ObservableProperty] private bool _isEditorOpen;
    [ObservableProperty] private string _editorError = string.Empty;

    // Editor Fields (7 Tabs)
    [ObservableProperty] private Guid? _editingProductId;
    [ObservableProperty] private string _sku = string.Empty;
    [ObservableProperty] private string _primaryBarcode = string.Empty;
    [ObservableProperty] private string _productName = string.Empty;
    [ObservableProperty] private ProductCategory? _selectedCategory;
    [ObservableProperty] private bool _isMedicine = true;
    [ObservableProperty] private string _productStatus = "Active";
    [ObservableProperty] private string _description = string.Empty;

    // Tab 2: Medicine Details
    [ObservableProperty] private string _genericName = string.Empty;
    [ObservableProperty] private string _activeIngredient = string.Empty;
    [ObservableProperty] private string _strength = string.Empty;
    [ObservableProperty] private DosageForm? _selectedDosageForm;
    [ObservableProperty] private string _routeOfAdministration = string.Empty;
    [ObservableProperty] private Manufacturer? _selectedManufacturer;
    [ObservableProperty] private string _prescriptionClass = "OTC";
    [ObservableProperty] private string _storageConditions = string.Empty;

    // Tab 3: Packaging & Units
    [ObservableProperty] private Unit? _selectedBaseUnit;
    [ObservableProperty] private Unit? _selectedPurchaseUnit;
    [ObservableProperty] private Unit? _selectedSaleUnit;
    [ObservableProperty] private string _purchaseToBaseFactor = "1";
    [ObservableProperty] private string _saleToBaseFactor = "1";
    [ObservableProperty] private string _newExtraBarcode = string.Empty;

    // Tab 4: Pricing & Tax
    [ObservableProperty] private string _costPrice = "0.00";
    [ObservableProperty] private string _retailPrice = "0.00";
    [ObservableProperty] private TaxCode? _selectedTaxCode;
    [ObservableProperty] private string _estimatedMarginDisplay = "0.0%";

    // Tab 5: Inventory Rules
    [ObservableProperty] private bool _trackBatch = true;
    [ObservableProperty] private bool _trackExpiry = true;
    [ObservableProperty] private bool _allowNegativeStock;
    [ObservableProperty] private string _reorderLevel = "10";
    [ObservableProperty] private string _maxStockLevel = "1000";
    [ObservableProperty] private Warehouse? _selectedDefaultWarehouse;

    // Tab 6: Regulatory
    [ObservableProperty] private string _registrationNumber = string.Empty;
    [ObservableProperty] private bool _isColdChain;
    [ObservableProperty] private bool _isControlled;
    [ObservableProperty] private string _controlledSchedule = string.Empty;

    public ObservableCollection<ProductSummaryDto> Products { get; } = new();
    public ObservableCollection<ProductCategory> Categories { get; } = new();
    public ObservableCollection<ProductCategory> FilterCategories { get; } = new();
    public ObservableCollection<Unit> Units { get; } = new();
    public ObservableCollection<Manufacturer> Manufacturers { get; } = new();
    public ObservableCollection<DosageForm> DosageForms { get; } = new();
    public ObservableCollection<TaxCode> TaxCodes { get; } = new();
    public ObservableCollection<Warehouse> Warehouses { get; } = new();
    public ObservableCollection<string> AdditionalBarcodes { get; } = new();
    public ObservableCollection<ProductAttachment> Attachments { get; } = new();
    public ObservableCollection<AuditLog> ProductAuditLogs { get; } = new();

    public ObservableCollection<string> StatusFilters { get; } = new() { "All", "Active", "Inactive", "Discontinued" };
    public ObservableCollection<string> ProductStatuses { get; } = new() { "Active", "Inactive", "Discontinued" };
    public ObservableCollection<string> PrescriptionClasses { get; } = new() { "OTC", "PrescriptionOnly", "Controlled" };

    public bool CanCreate => _userSession.HasPermission(PermissionKeys.ProductCreate);
    public bool CanUpdate => _userSession.HasPermission(PermissionKeys.ProductUpdate);

    public ProductsViewModel(
        IProductService productService,
        IOrganizationService organizationService,
        IAuditService auditService,
        IUserSession userSession,
        IDialogService dialogService)
    {
        _productService = productService;
        _organizationService = organizationService;
        _auditService = auditService;
        _userSession = userSession;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        await LoadLookupsAsync();
        await LoadProductsAsync();
    }

    private async Task LoadLookupsAsync()
    {
        var cats = await _productService.GetCategoriesAsync();
        Categories.Clear();
        FilterCategories.Clear();
        FilterCategories.Add(new ProductCategory { Id = Guid.Empty, Name = "All Categories" });
        foreach (var c in cats)
        {
            Categories.Add(c);
            FilterCategories.Add(c);
        }
        SelectedFilterCategory = FilterCategories[0];

        var units = await _productService.GetUnitsAsync();
        Units.Clear();
        foreach (var u in units) Units.Add(u);

        var mfrs = await _productService.GetManufacturersAsync();
        Manufacturers.Clear();
        foreach (var m in mfrs) Manufacturers.Add(m);

        var forms = await _productService.GetDosageFormsAsync();
        DosageForms.Clear();
        foreach (var f in forms) DosageForms.Add(f);

        var taxes = await _organizationService.GetTaxCodesAsync();
        TaxCodes.Clear();
        foreach (var t in taxes) TaxCodes.Add(t);

        var warehouses = await _organizationService.GetWarehousesAsync();
        Warehouses.Clear();
        foreach (var w in warehouses) Warehouses.Add(w);
    }

    [RelayCommand]
    private async Task LoadProductsAsync()
    {
        var catId = SelectedFilterCategory?.Id == Guid.Empty ? null : SelectedFilterCategory?.Id;
        var items = await _productService.GetProductsAsync(SearchQuery, catId, SelectedStatusFilter);
        Products.Clear();
        foreach (var p in items) Products.Add(p);
    }

    [RelayCommand]
    private void BeginNewProduct()
    {
        if (!CanCreate)
        {
            _dialogService.ShowError("Access Denied", "You do not have permission to create products.");
            return;
        }

        EditingProductId = null;
        EditorError = string.Empty;
        Sku = string.Empty;
        PrimaryBarcode = string.Empty;
        ProductName = string.Empty;
        SelectedCategory = Categories.FirstOrDefault();
        IsMedicine = true;
        ProductStatus = "Active";
        Description = string.Empty;

        GenericName = string.Empty;
        ActiveIngredient = string.Empty;
        Strength = string.Empty;
        SelectedDosageForm = DosageForms.FirstOrDefault();
        RouteOfAdministration = SelectedDosageForm?.DefaultRoute ?? "Oral";
        SelectedManufacturer = Manufacturers.FirstOrDefault();
        PrescriptionClass = "OTC";
        StorageConditions = "Store below 25°C in a dry place";

        SelectedBaseUnit = Units.FirstOrDefault();
        SelectedPurchaseUnit = Units.FirstOrDefault();
        SelectedSaleUnit = Units.FirstOrDefault();
        PurchaseToBaseFactor = "1";
        SaleToBaseFactor = "1";
        AdditionalBarcodes.Clear();

        CostPrice = "0.00";
        RetailPrice = "0.00";
        SelectedTaxCode = TaxCodes.FirstOrDefault(t => t.IsDefault) ?? TaxCodes.FirstOrDefault();
        UpdateMargin();

        TrackBatch = true;
        TrackExpiry = true;
        AllowNegativeStock = false;
        ReorderLevel = "10";
        MaxStockLevel = "1000";
        SelectedDefaultWarehouse = Warehouses.FirstOrDefault(w => w.IsDefault) ?? Warehouses.FirstOrDefault();

        RegistrationNumber = string.Empty;
        IsColdChain = false;
        IsControlled = false;
        ControlledSchedule = string.Empty;
        Attachments.Clear();
        ProductAuditLogs.Clear();

        IsEditorOpen = true;
    }

    [RelayCommand]
    private async Task BeginEditProductAsync(ProductSummaryDto? summary)
    {
        if (summary is null) return;
        if (!CanUpdate)
        {
            _dialogService.ShowError("Access Denied", "You do not have permission to edit products.");
            return;
        }

        var product = await _productService.GetProductByIdAsync(summary.Id);
        if (product is null) return;

        EditingProductId = product.Id;
        EditorError = string.Empty;
        Sku = product.Sku;
        PrimaryBarcode = product.PrimaryBarcode;
        ProductName = product.Name;
        SelectedCategory = Categories.FirstOrDefault(c => c.Id == product.CategoryId);
        IsMedicine = product.IsMedicine;
        ProductStatus = product.Status;
        Description = product.Description;

        GenericName = product.GenericName;
        ActiveIngredient = product.ActiveIngredient;
        Strength = product.Strength;
        SelectedDosageForm = DosageForms.FirstOrDefault(d => d.Id == product.DosageFormId);
        RouteOfAdministration = product.RouteOfAdministration;
        SelectedManufacturer = Manufacturers.FirstOrDefault(m => m.Id == product.ManufacturerId);
        PrescriptionClass = product.PrescriptionClass;
        StorageConditions = product.StorageConditions;

        SelectedBaseUnit = Units.FirstOrDefault(u => u.Id == product.BaseUnitId);
        SelectedPurchaseUnit = Units.FirstOrDefault(u => u.Id == product.PurchaseUnitId);
        SelectedSaleUnit = Units.FirstOrDefault(u => u.Id == product.SaleUnitId);
        PurchaseToBaseFactor = product.PurchaseToBaseFactor.ToString("0.####");
        SaleToBaseFactor = product.SaleToBaseFactor.ToString("0.####");

        AdditionalBarcodes.Clear();
        foreach (var b in product.Barcodes.Where(x => !x.IsPrimary))
        {
            AdditionalBarcodes.Add(b.Barcode);
        }

        CostPrice = product.CostPrice.ToString("0.00");
        RetailPrice = product.RetailPrice.ToString("0.00");
        SelectedTaxCode = TaxCodes.FirstOrDefault(t => t.Id == product.TaxCodeId);
        UpdateMargin();

        TrackBatch = product.TrackBatch;
        TrackExpiry = product.TrackExpiry;
        AllowNegativeStock = product.AllowNegativeStock;
        ReorderLevel = product.ReorderLevel.ToString("0.##");
        MaxStockLevel = product.MaxStockLevel.ToString("0.##");
        SelectedDefaultWarehouse = Warehouses.FirstOrDefault(w => w.Id == product.DefaultWarehouseId);

        RegistrationNumber = product.RegistrationNumber;
        IsColdChain = product.IsColdChain;
        IsControlled = product.IsControlled;
        ControlledSchedule = product.ControlledSchedule;

        Attachments.Clear();
        foreach (var a in product.Attachments) Attachments.Add(a);

        var logs = await _auditService.GetLogsAsync(search: product.Sku, maxRows: 50);
        ProductAuditLogs.Clear();
        foreach (var l in logs) ProductAuditLogs.Add(l);

        IsEditorOpen = true;
    }

    partial void OnCostPriceChanged(string value) => UpdateMargin();
    partial void OnRetailPriceChanged(string value) => UpdateMargin();

    private void UpdateMargin()
    {
        if (decimal.TryParse(CostPrice, out var cost) &&
            decimal.TryParse(RetailPrice, out var retail) &&
            retail > 0)
        {
            var margin = (retail - cost) / retail;
            EstimatedMarginDisplay = $"{margin:P1}";
        }
        else
        {
            EstimatedMarginDisplay = "0.0%";
        }
    }

    [RelayCommand]
    private void AddExtraBarcode()
    {
        if (!string.IsNullOrWhiteSpace(NewExtraBarcode) && !AdditionalBarcodes.Contains(NewExtraBarcode.Trim()))
        {
            AdditionalBarcodes.Add(NewExtraBarcode.Trim());
            NewExtraBarcode = string.Empty;
        }
    }

    [RelayCommand]
    private void CancelEditor()
    {
        IsEditorOpen = false;
        EditorError = string.Empty;
    }

    [RelayCommand]
    private async Task SaveProductAsync()
    {
        EditorError = string.Empty;

        if (!decimal.TryParse(PurchaseToBaseFactor, out var pFactor) ||
            !decimal.TryParse(SaleToBaseFactor, out var sFactor) ||
            !decimal.TryParse(CostPrice, out var cost) ||
            !decimal.TryParse(RetailPrice, out var retail) ||
            !decimal.TryParse(ReorderLevel, out var reorder) ||
            !decimal.TryParse(MaxStockLevel, out var maxStock))
        {
            EditorError = "Please ensure all numeric fields (conversion factors, prices, stock levels) are valid numbers.";
            return;
        }

        var request = new SaveProductRequest
        {
            Id = EditingProductId,
            Sku = Sku,
            PrimaryBarcode = PrimaryBarcode,
            Name = ProductName,
            CategoryId = SelectedCategory?.Id ?? Guid.Empty,
            IsMedicine = IsMedicine,
            Status = ProductStatus,
            Description = Description,

            GenericName = GenericName,
            ActiveIngredient = ActiveIngredient,
            Strength = Strength,
            DosageFormId = SelectedDosageForm?.Id,
            RouteOfAdministration = RouteOfAdministration,
            ManufacturerId = SelectedManufacturer?.Id,
            PrescriptionClass = PrescriptionClass,
            StorageConditions = StorageConditions,

            BaseUnitId = SelectedBaseUnit?.Id ?? Guid.Empty,
            PurchaseUnitId = SelectedPurchaseUnit?.Id ?? Guid.Empty,
            SaleUnitId = SelectedSaleUnit?.Id ?? Guid.Empty,
            PurchaseToBaseFactor = pFactor,
            SaleToBaseFactor = sFactor,
            AdditionalBarcodes = AdditionalBarcodes.ToList(),

            CostPrice = cost,
            RetailPrice = retail,
            TaxCodeId = SelectedTaxCode?.Id,

            TrackBatch = TrackBatch,
            TrackExpiry = TrackExpiry,
            AllowNegativeStock = AllowNegativeStock,
            ReorderLevel = reorder,
            MaxStockLevel = maxStock,
            DefaultWarehouseId = SelectedDefaultWarehouse?.Id,

            RegistrationNumber = RegistrationNumber,
            IsColdChain = IsColdChain,
            IsControlled = IsControlled,
            ControlledSchedule = ControlledSchedule
        };

        var (succeeded, error, _) = await _productService.SaveProductAsync(request);
        if (!succeeded)
        {
            EditorError = error;
            return;
        }

        IsEditorOpen = false;
        await LoadProductsAsync();
    }

    [RelayCommand]
    private async Task DeactivateProductAsync(ProductSummaryDto? summary)
    {
        if (summary is null || !CanUpdate) return;

        if (!_dialogService.Confirm("Deactivate Product", $"Deactivate '{summary.Name}' ({summary.Sku})?", "Deactivate", isDestructive: true))
        {
            return;
        }

        var (succeeded, error) = await _productService.DeactivateProductAsync(summary.Id, $"Deactivated by {_userSession.CurrentUser.Username}");
        if (!succeeded)
        {
            _dialogService.ShowError("Error", error);
            return;
        }

        await LoadProductsAsync();
    }
}
