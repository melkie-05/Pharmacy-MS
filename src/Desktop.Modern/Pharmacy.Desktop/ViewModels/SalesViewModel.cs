using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Pos;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class SalesViewModel : ViewModelBase
{
    private readonly IPosService _posService;
    private readonly IOrganizationService _organizationService;
    private readonly IDialogService _dialogService;
    private readonly IDocumentPrintService _printService;

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private Sale? _selectedSale;
    [ObservableProperty] private string _returnReason = string.Empty;
    [ObservableProperty] private string _returnDisposition = "Quarantine";

    public ObservableCollection<Sale> Sales { get; } = new();
    public ObservableCollection<string> Dispositions { get; } = new() { "Quarantine", "Restock", "WriteOff" };

    public SalesViewModel(
        IPosService posService,
        IOrganizationService organizationService,
        IDialogService dialogService,
        IDocumentPrintService printService)
    {
        _posService = posService;
        _organizationService = organizationService;
        _dialogService = dialogService;
        _printService = printService;
    }

    public override async Task InitializeAsync() => await LoadSalesAsync();

    [RelayCommand]
    private async Task LoadSalesAsync()
    {
        var items = await _posService.GetSalesAsync(SearchQuery);
        Sales.Clear();
        foreach (var s in items) Sales.Add(s);
    }

    [RelayCommand]
    private async Task ReprintReceiptAsync(Sale? sale)
    {
        if (sale is null) return;
        var fullSale = await _posService.GetSaleByIdAsync(sale.Id);
        var org = await _organizationService.GetOrganizationAsync();
        if (fullSale is not null)
        {
            _printService.ShowPrintPreview(_printService.BuildSaleInvoice(fullSale, org));
        }
    }

    [RelayCommand]
    private async Task ProcessFullReturnAsync()
    {
        if (SelectedSale is null)
        {
            _dialogService.ShowError("Select Sale", "Select a completed sale to process a return.");
            return;
        }

        var fullSale = await _posService.GetSaleByIdAsync(SelectedSale.Id);
        if (fullSale is null || fullSale.Lines.Count == 0) return;

        var lines = new List<ReturnLineRequest>();
        foreach (var line in fullSale.Lines)
        {
            var batchId = line.BatchAllocations.FirstOrDefault()?.BatchId ?? Guid.Empty;
            if (batchId == Guid.Empty) continue;
            lines.Add(new ReturnLineRequest
            {
                ProductId = line.ProductId,
                BatchId = batchId,
                Quantity = line.Quantity,
                RefundAmount = line.LineTotal
            });
        }

        var (ok, err, _) = await _posService.ProcessReturnAsync(new ProcessReturnRequest
        {
            OriginalSaleId = fullSale.Id,
            RefundMethod = "Cash",
            Reason = ReturnReason,
            Disposition = ReturnDisposition,
            Lines = lines
        });

        if (!ok) { _dialogService.ShowError("Return Failed", err); return; }

        ReturnReason = string.Empty;
        _dialogService.ShowInfo("Return Processed", "Sale return and refund posted to ledger.");
        await LoadSalesAsync();
    }
}
