using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class ConsolidatedFinancialsViewModel : ViewModelBase
{
    private readonly IReportService _reportService;
    private readonly IPosService _posService;
    private readonly IOrganizationService _organizationService;

    [ObservableProperty] private DateTime _fromDate = DateTime.UtcNow.Date.AddDays(-30);
    [ObservableProperty] private DateTime _toDate = DateTime.UtcNow.Date.AddDays(1);
    [ObservableProperty] private string _revenue = "0.00 ETB";
    [ObservableProperty] private string _estimatedCogs = "0.00 ETB";
    [ObservableProperty] private string _grossProfit = "0.00 ETB";
    [ObservableProperty] private string _vatCollected = "0.00 ETB";
    public ObservableCollection<Sale> Sales { get; } = new();

    public ConsolidatedFinancialsViewModel(IReportService reportService, IPosService posService, IOrganizationService organizationService)
    { _reportService = reportService; _posService = posService; _organizationService = organizationService; }

    public override async Task InitializeAsync() => await LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        var sales = await _posService.GetSalesAsync(fromUtc: FromDate.ToUniversalTime(), toUtc: ToDate.ToUniversalTime());
        Sales.Clear(); foreach (var s in sales) Sales.Add(s);
        var completed = sales.Where(s => s.Status == "Completed").ToList();
        var revenue = completed.Sum(s => s.GrandTotal);
        var vat = completed.Sum(s => s.TaxTotal);
        // estimate COGS from subtotal - rough margin not stored; show subtotal as proxy
        var cogs = completed.Sum(s => s.Subtotal - s.DiscountTotal) * 0.7m; // conservative estimate label in UI
        Revenue = $"{revenue:N2} ETB";
        EstimatedCogs = $"{cogs:N2} ETB (estimate)";
        GrossProfit = $"{(revenue - cogs):N2} ETB (estimate)";
        VatCollected = $"{vat:N2} ETB";
    }
}
