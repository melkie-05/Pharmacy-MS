using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly IOrganizationService _organizationService;
    private readonly ISystemSettingService _settingService;
    private readonly IEthiopianCalendarService _calendarService;
    private readonly IBackupService _backupService;
    private readonly ISyncService _syncService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private int _selectedTabIndex;

    // Business & License
    [ObservableProperty] private Guid _organizationId;
    [ObservableProperty] private string _legalName = string.Empty;
    [ObservableProperty] private string _tradeName = string.Empty;
    [ObservableProperty] private string _tin = string.Empty;
    [ObservableProperty] private string _vatRegistrationNumber = string.Empty;
    [ObservableProperty] private string _pharmacyType = "CommunityPharmacy";
    [ObservableProperty] private string _licenseNumber = string.Empty;
    [ObservableProperty] private DateTime? _licenseExpiryDate;
    [ObservableProperty] private string _technicalManagerName = string.Empty;
    [ObservableProperty] private string _orgPhone = string.Empty;
    [ObservableProperty] private string _orgEmail = string.Empty;
    [ObservableProperty] private string _orgAddress = string.Empty;
    [ObservableProperty] private string _defaultCurrency = "ETB";

    // Branches, Warehouses, Registers
    [ObservableProperty] private Branch? _selectedBranch;
    [ObservableProperty] private string _newBranchCode = string.Empty;
    [ObservableProperty] private string _newBranchName = string.Empty;
    [ObservableProperty] private string _newWarehouseCode = string.Empty;
    [ObservableProperty] private string _newWarehouseName = string.Empty;
    [ObservableProperty] private bool _newWarehouseColdChain;
    [ObservableProperty] private string _newRegisterCode = string.Empty;
    [ObservableProperty] private string _newRegisterName = string.Empty;

    // Tax Codes
    [ObservableProperty] private TaxCode? _selectedTaxCode;
    [ObservableProperty] private string _taxCodeInput = string.Empty;
    [ObservableProperty] private string _taxNameInput = string.Empty;
    [ObservableProperty] private string _taxTypeInput = "StandardVat";
    [ObservableProperty] private string _taxRateInput = "0.15";
    [ObservableProperty] private bool _taxIsInclusive = true;
    [ObservableProperty] private bool _taxIsDefault;

    // Calendar & Localization
    [ObservableProperty] private string _calendarMode = "Gregorian";
    [ObservableProperty] private string _languageCulture = "en-US";
    [ObservableProperty] private string _liveGregorianPreview = string.Empty;
    [ObservableProperty] private string _liveEthiopianPreview = string.Empty;

    public ObservableCollection<string> PharmacyTypes { get; } = new()
    {
        "CommunityPharmacy",
        "DrugStore",
        "HospitalPharmacy",
        "MedicalStore",
        "PharmacyChain"
    };

    public ObservableCollection<string> Currencies { get; } = new() { "ETB", "USD", "EUR" };
    public ObservableCollection<string> CalendarModes { get; } = new() { "Gregorian", "Ethiopian", "Dual" };
    public ObservableCollection<string> Languages { get; } = new() { "en-US", "am-ET" };
    public ObservableCollection<string> TaxTypes { get; } = new() { "StandardVat", "ZeroRated", "Exempt", "Other" };

    public ObservableCollection<Branch> Branches { get; } = new();
    public ObservableCollection<Warehouse> Warehouses { get; } = new();
    public ObservableCollection<CashRegister> CashRegisters { get; } = new();
    public ObservableCollection<TaxCode> TaxCodes { get; } = new();
    public ObservableCollection<Device> Devices { get; } = new();
    public ObservableCollection<BackupHistory> BackupHistories { get; } = new();
    public ObservableCollection<SyncOutboxEvent> SyncOutboxEvents { get; } = new();

    public SettingsViewModel(
        IOrganizationService organizationService,
        ISystemSettingService settingService,
        IEthiopianCalendarService calendarService,
        IBackupService backupService,
        ISyncService syncService,
        IDialogService dialogService)
    {
        _organizationService = organizationService;
        _settingService = settingService;
        _calendarService = calendarService;
        _backupService = backupService;
        _syncService = syncService;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        var org = await _organizationService.GetOrganizationAsync();
        OrganizationId = org.Id;
        LegalName = org.LegalName;
        TradeName = org.TradeName;
        Tin = org.Tin;
        VatRegistrationNumber = org.VatRegistrationNumber;
        PharmacyType = org.PharmacyType;
        LicenseNumber = org.LicenseNumber;
        LicenseExpiryDate = org.LicenseExpiryDateUtc;
        TechnicalManagerName = org.TechnicalManagerName;
        OrgPhone = org.Phone;
        OrgEmail = org.Email;
        OrgAddress = org.Address;
        DefaultCurrency = org.DefaultCurrency;

        CalendarMode = await _settingService.GetValueAsync("Localization.DefaultCalendar", "Gregorian");
        LanguageCulture = await _settingService.GetValueAsync("Localization.DefaultLanguage", "en-US");
        UpdateDatePreviews();

        await LoadBranchesAndFacilitiesAsync();
        await LoadTaxCodesAsync();
        await LoadDevicesAsync();
        await LoadBackupsAndSyncAsync();
    }

    private async Task LoadBackupsAndSyncAsync()
    {
        var backups = await _backupService.GetBackupHistoryAsync();
        BackupHistories.Clear();
        foreach (var b in backups) BackupHistories.Add(b);

        var outbox = await _syncService.GetOutboxEventsAsync();
        SyncOutboxEvents.Clear();
        foreach (var e in outbox) SyncOutboxEvents.Add(e);
    }

    [RelayCommand]
    private async Task CreateBackupNowAsync()
    {
        var (ok, err, entry) = await _backupService.CreateBackupAsync();
        if (!ok) { _dialogService.ShowError("Backup Failed", err); return; }

        _dialogService.ShowInfo("Backup Created", $"Backup '{entry?.FileName}' created and integrity verified.");
        await LoadBackupsAndSyncAsync();
    }

    private void UpdateDatePreviews()
    {
        var now = DateTime.Now;
        LiveGregorianPreview = now.ToString("dddd, MMM dd, yyyy");
        LiveEthiopianPreview = _calendarService.ToEthiopianDateString(now);
    }

    private async Task LoadBranchesAndFacilitiesAsync()
    {
        var branches = await _organizationService.GetBranchesAsync();
        Branches.Clear();
        foreach (var b in branches) Branches.Add(b);

        if (SelectedBranch is null && Branches.Count > 0)
        {
            SelectedBranch = Branches[0];
        }
        else if (SelectedBranch is not null)
        {
            await LoadBranchChildrenAsync(SelectedBranch.Id);
        }
    }

    partial void OnSelectedBranchChanged(Branch? value)
    {
        if (value is not null)
        {
            _ = LoadBranchChildrenAsync(value.Id);
        }
    }

    private async Task LoadBranchChildrenAsync(Guid branchId)
    {
        var warehouses = await _organizationService.GetWarehousesAsync(branchId);
        Warehouses.Clear();
        foreach (var w in warehouses) Warehouses.Add(w);

        var registers = await _organizationService.GetCashRegistersAsync(branchId);
        CashRegisters.Clear();
        foreach (var r in registers) CashRegisters.Add(r);
    }

    private async Task LoadTaxCodesAsync()
    {
        var codes = await _organizationService.GetTaxCodesAsync();
        TaxCodes.Clear();
        foreach (var t in codes) TaxCodes.Add(t);
    }

    private async Task LoadDevicesAsync()
    {
        var devices = await _organizationService.GetDevicesAsync();
        Devices.Clear();
        foreach (var d in devices) Devices.Add(d);
    }

    [RelayCommand]
    private async Task SaveOrganizationAsync()
    {
        var org = new Organization
        {
            Id = OrganizationId,
            LegalName = LegalName,
            TradeName = TradeName,
            Tin = Tin,
            VatRegistrationNumber = VatRegistrationNumber,
            PharmacyType = PharmacyType,
            LicenseNumber = LicenseNumber,
            LicenseExpiryDateUtc = LicenseExpiryDate?.ToUniversalTime(),
            TechnicalManagerName = TechnicalManagerName,
            Phone = OrgPhone,
            Email = OrgEmail,
            Address = OrgAddress,
            DefaultCurrency = DefaultCurrency
        };

        var (succeeded, error) = await _organizationService.SaveOrganizationAsync(org);
        if (!succeeded)
        {
            _dialogService.ShowError("Validation Error", error);
            return;
        }

        await _settingService.SetValueAsync("Localization.DefaultCurrency", DefaultCurrency, "Localization");
        _dialogService.ShowInfo("Saved", "Organization & license profile updated.");
    }

    [RelayCommand]
    private async Task AddBranchAsync()
    {
        var branch = new Branch
        {
            Code = NewBranchCode,
            Name = NewBranchName,
            IsActive = true
        };

        var (succeeded, error) = await _organizationService.SaveBranchAsync(branch);
        if (!succeeded)
        {
            _dialogService.ShowError("Branch Error", error);
            return;
        }

        NewBranchCode = string.Empty;
        NewBranchName = string.Empty;
        await LoadBranchesAndFacilitiesAsync();
    }

    [RelayCommand]
    private async Task AddWarehouseAsync()
    {
        if (SelectedBranch is null)
        {
            _dialogService.ShowError("Select Branch", "Please select a branch first.");
            return;
        }

        var wh = new Warehouse
        {
            BranchId = SelectedBranch.Id,
            Code = NewWarehouseCode,
            Name = NewWarehouseName,
            IsColdChainCapable = NewWarehouseColdChain,
            IsActive = true
        };

        var (succeeded, error) = await _organizationService.SaveWarehouseAsync(wh);
        if (!succeeded)
        {
            _dialogService.ShowError("Warehouse Error", error);
            return;
        }

        NewWarehouseCode = string.Empty;
        NewWarehouseName = string.Empty;
        NewWarehouseColdChain = false;
        await LoadBranchChildrenAsync(SelectedBranch.Id);
    }

    [RelayCommand]
    private async Task AddRegisterAsync()
    {
        if (SelectedBranch is null)
        {
            _dialogService.ShowError("Select Branch", "Please select a branch first.");
            return;
        }

        var reg = new CashRegister
        {
            BranchId = SelectedBranch.Id,
            Code = NewRegisterCode,
            Name = NewRegisterName,
            IsActive = true
        };

        var (succeeded, error) = await _organizationService.SaveCashRegisterAsync(reg);
        if (!succeeded)
        {
            _dialogService.ShowError("Register Error", error);
            return;
        }

        NewRegisterCode = string.Empty;
        NewRegisterName = string.Empty;
        await LoadBranchChildrenAsync(SelectedBranch.Id);
    }

    [RelayCommand]
    private async Task SaveTaxCodeAsync()
    {
        if (!decimal.TryParse(TaxRateInput, out var rate))
        {
            _dialogService.ShowError("Invalid Rate", "Enter a valid decimal rate (e.g., 0.15 for 15%).");
            return;
        }

        var tax = new TaxCode
        {
            Code = TaxCodeInput,
            Name = TaxNameInput,
            TaxType = TaxTypeInput,
            Rate = rate,
            IsInclusive = TaxIsInclusive,
            IsDefault = TaxIsDefault,
            IsActive = true
        };

        var (succeeded, error) = await _organizationService.SaveTaxCodeAsync(tax);
        if (!succeeded)
        {
            _dialogService.ShowError("Tax Code Error", error);
            return;
        }

        TaxCodeInput = string.Empty;
        TaxNameInput = string.Empty;
        TaxRateInput = "0.15";
        await LoadTaxCodesAsync();
    }

    [RelayCommand]
    private async Task SaveLocalizationAsync()
    {
        await _settingService.SetValueAsync("Localization.DefaultCalendar", CalendarMode, "Localization");
        await _settingService.SetValueAsync("Localization.DefaultLanguage", LanguageCulture, "Localization");
        await _settingService.SetValueAsync("Localization.DefaultCurrency", DefaultCurrency, "Localization");
        UpdateDatePreviews();
        _dialogService.ShowInfo("Localization Saved", "Calendar, currency, and language settings updated.");
    }
}
