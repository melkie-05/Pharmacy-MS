using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class CashViewModel : ViewModelBase
{
    private readonly ICashService _cashService;
    private readonly IOrganizationService _organizationService;
    private readonly IDialogService _dialogService;

    private Guid _branchId;
    private Guid _registerId;

    [ObservableProperty] private CashShift? _activeShift;
    [ObservableProperty] private string _shiftStatusText = "Closed";
    [ObservableProperty] private string _openingFloatInput = "1000.00";
    [ObservableProperty] private string _countedCashInput = "0.00";
    [ObservableProperty] private string _closingNotes = string.Empty;

    // Expenses
    [ObservableProperty] private string _expenseCategory = "Utilities";
    [ObservableProperty] private string _expenseDescription = string.Empty;
    [ObservableProperty] private string _expenseAmount = "0.00";

    public ObservableCollection<CashShift> ShiftHistory { get; } = new();
    public ObservableCollection<Expense> Expenses { get; } = new();
    public ObservableCollection<string> ExpenseCategories { get; } = new() { "Utilities", "Supplies", "Transport", "Maintenance", "Other" };

    public CashViewModel(ICashService cashService, IOrganizationService organizationService, IDialogService dialogService)
    {
        _cashService = cashService;
        _organizationService = organizationService;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        var branches = await _organizationService.GetBranchesAsync();
        if (branches.Count > 0) _branchId = branches[0].Id;

        var registers = await _organizationService.GetCashRegistersAsync(_branchId);
        if (registers.Count > 0) _registerId = registers[0].Id;

        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        ActiveShift = await _cashService.GetActiveShiftAsync(_registerId);
        ShiftStatusText = ActiveShift is not null ? $"Open ({ActiveShift.ShiftNumber})" : "No Open Shift";
        if (ActiveShift is not null)
        {
            CountedCashInput = ActiveShift.ExpectedCash.ToString("0.00");
        }

        var shifts = await _cashService.GetShiftHistoryAsync();
        ShiftHistory.Clear();
        foreach (var s in shifts) ShiftHistory.Add(s);

        var exps = await _cashService.GetExpensesAsync();
        Expenses.Clear();
        foreach (var e in exps) Expenses.Add(e);
    }

    [RelayCommand]
    private async Task OpenShiftAsync()
    {
        if (!decimal.TryParse(OpeningFloatInput, out var floatAmt) || floatAmt < 0)
        {
            _dialogService.ShowError("Invalid Amount", "Enter a valid non-negative opening float.");
            return;
        }

        var (ok, err, _) = await _cashService.OpenShiftAsync(_branchId, _registerId, floatAmt);
        if (!ok) { _dialogService.ShowError("Open Shift Failed", err); return; }

        await RefreshAsync();
    }

    [RelayCommand]
    private async Task CloseShiftAsync()
    {
        if (ActiveShift is null)
        {
            _dialogService.ShowError("No Open Shift", "There is no open shift to close.");
            return;
        }

        if (!decimal.TryParse(CountedCashInput, out var counted) || counted < 0)
        {
            _dialogService.ShowError("Invalid Amount", "Enter a valid counted cash amount.");
            return;
        }

        var (ok, err) = await _cashService.CloseShiftAsync(ActiveShift.Id, counted, ClosingNotes);
        if (!ok) { _dialogService.ShowError("Close Shift Failed", err); return; }

        ClosingNotes = string.Empty;
        _dialogService.ShowInfo("Shift Closed", "Cash shift closed and reconciled.");
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task RecordExpenseAsync()
    {
        if (!decimal.TryParse(ExpenseAmount, out var amt) || amt <= 0)
        {
            _dialogService.ShowError("Invalid Amount", "Enter a positive expense amount.");
            return;
        }

        var (ok, err) = await _cashService.RecordExpenseAsync(new Expense
        {
            BranchId = _branchId,
            CashShiftId = ActiveShift?.Id,
            Category = ExpenseCategory,
            Description = ExpenseDescription,
            Amount = amt,
            PaymentMethod = "Cash"
        });

        if (!ok) { _dialogService.ShowError("Expense Error", err); return; }

        ExpenseDescription = string.Empty;
        ExpenseAmount = "0.00";
        await RefreshAsync();
    }
}
