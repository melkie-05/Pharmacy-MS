using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Catalogue;
using Pharmacy.Desktop.Services;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class LabelDesignerViewModel : ViewModelBase
{
    private readonly IProductService _productService;
    private readonly IOrganizationService _organizationService;
    private readonly IDocumentPrintService _printService;

    [ObservableProperty] private string _selectedTemplate = "Shelf strip";
    [ObservableProperty] private ProductSummaryDto? _selectedProduct;
    [ObservableProperty] private string _previewTitle = "Paracetamol 500 mg Tablet";
    [ObservableProperty] private string _previewSubtitle = "Brand: Panadol";
    [ObservableProperty] private string _previewBarcode = "629100100002";
    [ObservableProperty] private string _previewBatchExpiry = "Batch B-PAR881  Exp 08/2027";
    [ObservableProperty] private string _previewPrice = "ETB 5.50 / tab";
    [ObservableProperty] private string _fontSizePt = "11 pt";
    [ObservableProperty] private string _barcodeType = "EAN-13";
    [ObservableProperty] private bool _showPrice = true;
    [ObservableProperty] private bool _showExpiry = true;
    [ObservableProperty] private bool _bilingualText = true;
    [ObservableProperty] private string _copies = "40";

    public ObservableCollection<string> Templates { get; } = new() { "Shelf strip", "Vial label", "Batch sticker" };
    public ObservableCollection<string> BarcodeTypes { get; } = new() { "EAN-13", "Code-128", "QR Code" };
    public ObservableCollection<ProductSummaryDto> Products { get; } = new();

    public LabelDesignerViewModel(
        IProductService productService,
        IOrganizationService organizationService,
        IDocumentPrintService printService)
    {
        _productService = productService;
        _organizationService = organizationService;
        _printService = printService;
    }

    public override async Task InitializeAsync()
    {
        var list = await _productService.GetProductsAsync();
        Products.Clear();
        foreach (var p in list) Products.Add(p);
        SelectedProduct ??= Products.FirstOrDefault();
    }

    partial void OnSelectedProductChanged(ProductSummaryDto? value)
    {
        if (value is null) return;
        PreviewTitle = $"{value.Name} {value.Strength}".Trim();
        PreviewSubtitle = $"Generic: {value.GenericName}";
        PreviewBarcode = string.IsNullOrWhiteSpace(value.PrimaryBarcode) ? value.Sku : value.PrimaryBarcode;
        PreviewPrice = $"ETB {value.RetailPrice:N2}";
    }

    [RelayCommand]
    private void SelectTemplate(string template) => SelectedTemplate = template;

    [RelayCommand]
    private async Task PrintLabelsAsync()
    {
        var org = await _organizationService.GetOrganizationAsync();
        var qty = int.TryParse(Copies, out var c) && c > 0 ? c : 1;
        var doc = _printService.BuildReportDocument(
            $"Barcode Labels ({SelectedTemplate} • {BarcodeType})",
            new[]
            {
                new PrintableLineItem
                {
                    Index = 1,
                    Description = $"{PreviewTitle} ({PreviewBarcode})",
                    UnitOrBatch = PreviewBatchExpiry,
                    Quantity = qty,
                    UnitPrice = SelectedProduct?.RetailPrice ?? 0m,
                    LineTotal = 0m
                }
            },
            0m,
            org);
        _printService.ShowPrintPreview(doc);
    }
}
