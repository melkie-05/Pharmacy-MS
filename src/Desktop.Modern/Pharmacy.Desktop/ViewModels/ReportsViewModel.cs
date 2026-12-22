using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class ReportsViewModel : ViewModelBase
{
    private readonly IReportService _reportService;
    private readonly IPosService _posService;
    private readonly IInventoryService _inventoryService;
    private readonly ISupplierService _supplierService;
    private readonly IOrganizationService _organizationService;
    private readonly IDialogService _dialogService;
    private readonly IDocumentPrintService _printService;

    [ObservableProperty] private int _selectedTabIndex;
    [ObservableProperty] private DateTime _fromDate = DateTime.UtcNow.Date.AddDays(-30);
    [ObservableProperty] private DateTime _toDate = DateTime.UtcNow.Date.AddDays(1);
    [ObservableProperty] private decimal _totalSalesAmount;
    [ObservableProperty] private decimal _inventoryValuation;

    public ObservableCollection<Sale> SalesReport { get; } = new();
    public ObservableCollection<StockBalanceDto> InventoryReport { get; } = new();
    public ObservableCollection<Supplier> SupplierBalances { get; } = new();

    public ReportsViewModel(
        IReportService reportService,
        IPosService posService,
        IInventoryService inventoryService,
        ISupplierService supplierService,
        IOrganizationService organizationService,
        IDialogService dialogService,
        IDocumentPrintService printService)
    {
        _reportService = reportService;
        _posService = posService;
        _inventoryService = inventoryService;
        _supplierService = supplierService;
        _organizationService = organizationService;
        _dialogService = dialogService;
        _printService = printService;
    }

    public override async Task InitializeAsync() => await LoadReportsAsync();

    [RelayCommand]
    private void SelectReportTab(string index)
    {
        if (int.TryParse(index, out var idx))
        {
            SelectedTabIndex = idx;
        }
    }

    [RelayCommand]
    private async Task LoadReportsAsync()
    {
        var sales = await _posService.GetSalesAsync(fromUtc: FromDate.ToUniversalTime(), toUtc: ToDate.ToUniversalTime());
        SalesReport.Clear();
        foreach (var s in sales) SalesReport.Add(s);
        TotalSalesAmount = sales.Where(s => s.Status == "Completed").Sum(s => s.GrandTotal);

        var stock = await _inventoryService.GetStockBalancesAsync();
        InventoryReport.Clear();
        foreach (var b in stock) InventoryReport.Add(b);
        InventoryValuation = stock.Sum(b => b.OnHandQuantity * b.UnitCost);

        var suppliers = await _supplierService.GetSuppliersAsync();
        SupplierBalances.Clear();
        foreach (var sup in suppliers) SupplierBalances.Add(sup);
    }

    [RelayCommand]
    private async Task ExportSalesCsvAsync()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "CSV Files (*.csv)|*.csv",
            FileName = $"sales_report_{DateTime.Now:yyyyMMdd}.csv"
        };

        if (dlg.ShowDialog() != true) return;
        var path = await _reportService.ExportSalesCsvAsync(FromDate.ToUniversalTime(), ToDate.ToUniversalTime(), dlg.FileName);
        _dialogService.ShowInfo("Export Complete", $"Sales report exported to:\n{path}");
    }

    [RelayCommand]
    private async Task PrintReportAsync()
    {
        var org = await _organizationService.GetOrganizationAsync();
        var lines = SalesReport.Select((s, idx) => new PrintableLineItem
        {
            Index = idx + 1,
            Description = $"{s.InvoiceNumber} ({s.CashierName})",
            UnitOrBatch = s.SoldAtUtc.ToString("yyyy-MM-dd HH:mm"),
            Quantity = s.Lines.Count,
            UnitPrice = s.Subtotal,
            LineTotal = s.GrandTotal
        }).ToList();

        var doc = _printService.BuildReportDocument("Sales Summary Report", lines, TotalSalesAmount, org);
        _printService.ShowPrintPreview(doc);
    }

    [RelayCommand]
    private async Task ExportInventoryCsvAsync()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "CSV Files (*.csv)|*.csv",
            FileName = $"inventory_valuation_{DateTime.Now:yyyyMMdd}.csv"
        };

        if (dlg.ShowDialog() != true) return;
        var path = await _reportService.ExportInventoryCsvAsync(dlg.FileName);
        _dialogService.ShowInfo("Export Complete", $"Inventory report exported to:\n{path}");
    }
}
