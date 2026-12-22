using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Security;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class SuppliersViewModel : ViewModelBase
{
    private readonly ISupplierService _supplierService;
    private readonly IUserSession _userSession;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private Supplier? _selectedSupplier;
    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private string _formError = string.Empty;

    // Editor fields
    [ObservableProperty] private Guid _editingId;
    [ObservableProperty] private string _code = string.Empty;
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _contactPerson = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _address = string.Empty;
    [ObservableProperty] private string _tin = string.Empty;
    [ObservableProperty] private string _paymentTermsDays = "30";
    [ObservableProperty] private string _creditLimit = "0.00";
    [ObservableProperty] private string _status = "Active";
    [ObservableProperty] private string _notes = string.Empty;

    public ObservableCollection<Supplier> Suppliers { get; } = new();
    public ObservableCollection<PurchaseOrder> PurchaseHistory { get; } = new();
    public ObservableCollection<string> StatusOptions { get; } = new() { "Active", "Inactive" };

    public bool CanManage => _userSession.HasPermission(PermissionKeys.SupplierManage);

    public SuppliersViewModel(
        ISupplierService supplierService,
        IUserSession userSession,
        IDialogService dialogService)
    {
        _supplierService = supplierService;
        _userSession = userSession;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        await LoadSuppliersAsync();
    }

    [RelayCommand]
    private async Task LoadSuppliersAsync()
    {
        var items = await _supplierService.GetSuppliersAsync(SearchQuery);
        Suppliers.Clear();
        foreach (var s in items) Suppliers.Add(s);
    }

    partial void OnSelectedSupplierChanged(Supplier? value)
    {
        if (value is not null)
        {
            _ = LoadHistoryAsync(value.Id);
        }
        else
        {
            PurchaseHistory.Clear();
        }
    }

    private async Task LoadHistoryAsync(Guid supplierId)
    {
        var history = await _supplierService.GetSupplierPurchaseHistoryAsync(supplierId);
        PurchaseHistory.Clear();
        foreach (var po in history) PurchaseHistory.Add(po);
    }

    [RelayCommand]
    private void BeginNew()
    {
        if (!CanManage)
        {
            _dialogService.ShowError("Access Denied", "You do not have permission to manage suppliers.");
            return;
        }

        EditingId = Guid.Empty;
        Code = string.Empty;
        Name = string.Empty;
        ContactPerson = string.Empty;
        Phone = string.Empty;
        Email = string.Empty;
        Address = string.Empty;
        Tin = string.Empty;
        PaymentTermsDays = "30";
        CreditLimit = "0.00";
        Status = "Active";
        Notes = string.Empty;
        FormError = string.Empty;
        IsEditing = true;
    }

    [RelayCommand]
    private void BeginEdit(Supplier? supplier)
    {
        if (supplier is null || !CanManage) return;

        EditingId = supplier.Id;
        Code = supplier.Code;
        Name = supplier.Name;
        ContactPerson = supplier.ContactPerson;
        Phone = supplier.Phone;
        Email = supplier.Email;
        Address = supplier.Address;
        Tin = supplier.Tin;
        PaymentTermsDays = supplier.PaymentTermsDays.ToString();
        CreditLimit = supplier.CreditLimit.ToString("0.00");
        Status = supplier.Status;
        Notes = supplier.Notes;
        FormError = string.Empty;
        IsEditing = true;
    }

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditing = false;
        FormError = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        FormError = string.Empty;
        if (!int.TryParse(PaymentTermsDays, out var terms) || !decimal.TryParse(CreditLimit, out var credit))
        {
            FormError = "Payment terms and credit limit must be valid numbers.";
            return;
        }

        var entity = new Supplier
        {
            Id = EditingId == Guid.Empty ? Guid.NewGuid() : EditingId,
            Code = Code,
            Name = Name,
            ContactPerson = ContactPerson,
            Phone = Phone,
            Email = Email,
            Address = Address,
            Tin = Tin,
            PaymentTermsDays = terms,
            CreditLimit = credit,
            Status = Status,
            Notes = Notes
        };

        var (succeeded, error) = await _supplierService.SaveSupplierAsync(entity);
        if (!succeeded)
        {
            FormError = error;
            return;
        }

        IsEditing = false;
        await LoadSuppliersAsync();
    }
}
