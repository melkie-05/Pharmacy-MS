using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Desktop.Services;

namespace Pharmacy.Desktop.ViewModels;

public sealed class BatchExpiryRow
{
    public Guid BatchId { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;
    public DateTime? ExpiryDateUtc { get; init; }
    public int? DaysLeft { get; init; }
    public decimal OnHandQuantity { get; init; }
    public decimal UnitCost { get; init; }
    public string FefoRank { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string DaysLeftDisplay => DaysLeft.HasValue ? $"{DaysLeft.Value} Days" : "N/A";
    public decimal ValueEtb => OnHandQuantity * UnitCost;
}

public sealed partial class BatchExpiryViewModel : ViewModelBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IUserSession _userSession;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _selectedBucket = "All";
    [ObservableProperty] private string _alertBannerText = "Checking batch expiry status...";
    [ObservableProperty] private BatchExpiryRow? _selectedBatch;

    // Right Quarantine & Disposal Panel
    [ObservableProperty] private string _actionType = "Quarantine & Mark for Disposal";
    [ObservableProperty] private string _reason = "Expired Stock (EFDA Protocol)";
    [ObservableProperty] private string _certificateNumber = $"DISP-{DateTime.UtcNow:yyyyMMdd}-01";
    [ObservableProperty] private string _witnessName = string.Empty;
    [ObservableProperty] private string _disposalMethod = "Incineration / Hazardous Pharmaceutical Waste";
    [ObservableProperty] private string _notes = string.Empty;

    public ObservableCollection<BatchExpiryRow> Batches { get; } = new();
    public ObservableCollection<string> Buckets { get; } = new() { "All", "Expired", "<= 30 Days", "<= 90 Days", "Quarantined", "Recalled / Disposed" };
    public ObservableCollection<string> ActionTypes { get; } = new()
    {
        "Quarantine & Mark for Disposal",
        "Safe Disposal",
        "Recall Hold",
        "Release to Active"
    };
    public ObservableCollection<string> DisposalMethods { get; } = new()
    {
        "Incineration / Hazardous Pharmaceutical Waste",
        "Supplier Return / Credit Claim",
        "EFDA Witnessed Destruction"
    };

    public BatchExpiryViewModel(
        IInventoryService inventoryService,
        IUserSession userSession,
        IDialogService dialogService)
    {
        _inventoryService = inventoryService;
        _userSession = userSession;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        WitnessName = _userSession.IsAuthenticated ? _userSession.CurrentUser.FullName : "Senior Pharmacist";
        await LoadBatchesAsync();
    }

    partial void OnSelectedBucketChanged(string value) => _ = LoadBatchesAsync();

    [RelayCommand]
    private async Task LoadBatchesAsync()
    {
        var all = await _inventoryService.GetStockBalancesAsync(search: SearchQuery);
        var today = DateTime.UtcNow.Date;

        var expiredCount = all.Count(b => b.ExpiryDateUtc.HasValue && b.ExpiryDateUtc.Value.Date <= today && b.BatchStatus == "Active");
        var near30Count = all.Count(b => b.ExpiryDateUtc.HasValue && b.ExpiryDateUtc.Value.Date > today && b.ExpiryDateUtc.Value.Date <= today.AddDays(30) && b.BatchStatus == "Active");
        AlertBannerText = $"CRITICAL BATCH ALERT: {expiredCount} Batch(es) Expired, {near30Count} Batch(es) Near Expiry (<= 30 Days). Immediate quarantine and FEFO review recommended.";

        var filtered = SelectedBucket switch
        {
            "Expired" => all.Where(b => b.ExpiryDateUtc.HasValue && b.ExpiryDateUtc.Value.Date <= today),
            "<= 30 Days" => all.Where(b => b.ExpiryDateUtc.HasValue && b.ExpiryDateUtc.Value.Date > today && b.ExpiryDateUtc.Value.Date <= today.AddDays(30)),
            "<= 90 Days" => all.Where(b => b.ExpiryDateUtc.HasValue && b.ExpiryDateUtc.Value.Date > today && b.ExpiryDateUtc.Value.Date <= today.AddDays(90)),
            "Quarantined" => all.Where(b => b.BatchStatus == "Quarantined"),
            "Recalled / Disposed" => all.Where(b => b.BatchStatus == "Recalled" || b.BatchStatus == "Disposed"),
            _ => all
        };

        var ordered = filtered
            .OrderBy(b => b.ExpiryDateUtc ?? DateTime.MaxValue)
            .ToList();

        Batches.Clear();
        var rank = 1;
        foreach (var item in ordered)
        {
            Batches.Add(new BatchExpiryRow
            {
                BatchId = item.BatchId,
                BatchNumber = item.BatchNumber,
                ProductName = item.ProductName,
                Sku = item.Sku,
                ExpiryDateUtc = item.ExpiryDateUtc,
                DaysLeft = item.DaysToExpiry,
                OnHandQuantity = item.OnHandQuantity,
                UnitCost = item.UnitCost,
                FefoRank = $"Rank #{rank++}",
                Status = item.IsExpired && item.BatchStatus == "Active" ? "EXPIRED" : item.BatchStatus
            });
        }

        if (SelectedBatch is null && Batches.Count > 0)
        {
            SelectedBatch = Batches[0];
        }
    }

    [RelayCommand]
    private async Task BulkQuarantineExpiredAsync()
    {
        if (!_dialogService.Confirm("Bulk Quarantine Expired", "Move all expired Active batches to Quarantined status so they cannot be sold at POS?", "Quarantine All", isDestructive: true))
        {
            return;
        }

        var (ok, err, count) = await _inventoryService.BulkQuarantineExpiredBatchesAsync();
        if (!ok) { _dialogService.ShowError("Error", err); return; }

        _dialogService.ShowInfo("Bulk Quarantine Complete", $"{count} expired batch(es) moved to Quarantined status.");
        await LoadBatchesAsync();
    }

    [RelayCommand]
    private async Task ProcessQuarantineOrderAsync()
    {
        if (SelectedBatch is null)
        {
            _dialogService.ShowError("Select Batch", "Select a batch from the table first.");
            return;
        }

        var (ok, err) = await _inventoryService.ProcessBatchDispositionAsync(
            SelectedBatch.BatchId,
            ActionType,
            Reason,
            CertificateNumber,
            WitnessName,
            DisposalMethod,
            Notes);

        if (!ok) { _dialogService.ShowError("Disposition Failed", err); return; }

        _dialogService.ShowInfo("Order Processed", $"Batch '{SelectedBatch.BatchNumber}' updated via {ActionType} and recorded in the audit log.");
        Notes = string.Empty;
        await LoadBatchesAsync();
    }
}
