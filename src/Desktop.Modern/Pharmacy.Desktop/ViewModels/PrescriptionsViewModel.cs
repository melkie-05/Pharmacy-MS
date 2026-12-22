using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Security;
using Pharmacy.Contracts.Catalogue;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class PrescriptionsViewModel : ViewModelBase
{
    private readonly IPrescriptionService _prescriptionService;
    private readonly ICustomerService _customerService;
    private readonly IProductService _productService;
    private readonly IOrganizationService _organizationService;
    private readonly IUserSession _userSession;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private int _selectedTabIndex;
    [ObservableProperty] private Customer? _selectedPatient;
    [ObservableProperty] private string _prescriberName = string.Empty;
    [ObservableProperty] private string _prescriberLicense = string.Empty;
    [ObservableProperty] private string _facilityName = string.Empty;
    [ObservableProperty] private ProductSummaryDto? _selectedProduct;
    [ObservableProperty] private string _prescribedQty = "10";
    [ObservableProperty] private string _directions = "1 tablet twice daily";
    [ObservableProperty] private Prescription? _selectedPrescription;

    public ObservableCollection<Prescription> Prescriptions { get; } = new();
    public ObservableCollection<Customer> Patients { get; } = new();
    public ObservableCollection<ProductSummaryDto> Products { get; } = new();
    public ObservableCollection<ControlledMedicineRegisterEntry> ControlledRegister { get; } = new();

    public bool CanAccessControlled => _userSession.HasPermission(PermissionKeys.ControlledDispense);

    public PrescriptionsViewModel(
        IPrescriptionService prescriptionService,
        ICustomerService customerService,
        IProductService productService,
        IOrganizationService organizationService,
        IUserSession userSession,
        IDialogService dialogService)
    {
        _prescriptionService = prescriptionService;
        _customerService = customerService;
        _productService = productService;
        _organizationService = organizationService;
        _userSession = userSession;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        var patients = await _customerService.GetCustomersAsync();
        Patients.Clear();
        foreach (var p in patients) Patients.Add(p);

        var products = await _productService.GetProductsAsync(statusFilter: "Active");
        Products.Clear();
        foreach (var pr in products) Products.Add(pr);

        await LoadPrescriptionsAsync();
        if (CanAccessControlled)
        {
            await LoadControlledRegisterAsync();
        }
    }

    [RelayCommand]
    private async Task LoadPrescriptionsAsync()
    {
        var list = await _prescriptionService.GetPrescriptionsAsync();
        Prescriptions.Clear();
        foreach (var rx in list) Prescriptions.Add(rx);
    }

    private async Task LoadControlledRegisterAsync()
    {
        var entries = await _prescriptionService.GetControlledRegisterAsync();
        ControlledRegister.Clear();
        foreach (var e in entries) ControlledRegister.Add(e);
    }

    [RelayCommand]
    private async Task CreatePrescriptionAsync()
    {
        if (SelectedPatient is null || SelectedProduct is null)
        {
            _dialogService.ShowError("Validation", "Select a patient and medicine.");
            return;
        }

        if (!decimal.TryParse(PrescribedQty, out var qty) || qty <= 0)
        {
            _dialogService.ShowError("Validation", "Enter a positive quantity.");
            return;
        }

        var rx = new Prescription
        {
            CustomerId = SelectedPatient.Id,
            PrescriberName = PrescriberName,
            PrescriberLicense = PrescriberLicense,
            FacilityName = FacilityName,
            Lines = new List<PrescriptionLine>
            {
                new()
                {
                    ProductId = SelectedProduct.Id,
                    PrescribedQuantity = qty,
                    Directions = Directions
                }
            }
        };

        var (ok, err, _) = await _prescriptionService.CreatePrescriptionAsync(rx);
        if (!ok) { _dialogService.ShowError("Prescription Error", err); return; }

        PrescriberName = string.Empty;
        await LoadPrescriptionsAsync();
    }

    [RelayCommand]
    private async Task DispenseSelectedAsync()
    {
        if (SelectedPrescription is null || SelectedPrescription.Lines.Count == 0) return;
        var line = SelectedPrescription.Lines.First();
        var remaining = line.PrescribedQuantity - line.DispensedQuantity;
        if (remaining <= 0) return;

        var warehouses = await _organizationService.GetWarehousesAsync();
        var wh = warehouses.FirstOrDefault();
        if (wh is null) return;

        var (ok, err) = await _prescriptionService.DispenseLineAsync(line.Id, remaining, wh.Id, wh.BranchId);
        if (!ok) { _dialogService.ShowError("Dispense Failed", err); return; }

        await LoadPrescriptionsAsync();
    }
}
