using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Security;
using Pharmacy.Desktop.Services;
using Pharmacy.Desktop.Views;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IServiceProvider _serviceProvider;
    private readonly ISystemSettingService _settingService;
    private readonly IUserSession _userSession;
    private readonly IAuthenticationService _authenticationService;
    private readonly IAuditService _auditService;
    private readonly IOrganizationService _organizationService;
    private readonly IEthiopianCalendarService _calendarService;
    private readonly ISyncService _syncService;

    private readonly List<(string Group, NavigationItem Item)> _allNavigationItems = new();

    [ObservableProperty] private bool _isSidebarExpanded = true;
    [ObservableProperty] private double _sidebarWidth = 244;
    [ObservableProperty] private ViewModelBase? _currentViewModel;
    [ObservableProperty] private string _pageTitle = "Overview";
    [ObservableProperty] private string _breadcrumb = "Pharmacy / Overview";
    [ObservableProperty] private string _branchContext = "Main Pharmacy";
    [ObservableProperty] private string _registerContext = "Workstation 01";
    [ObservableProperty] private string _currencyCode = "ETB";
    [ObservableProperty] private string _calendarMode = "GC";
    [ObservableProperty] private string _currentDateDisplay = DateTime.Now.ToString("MMM dd, yyyy");
    [ObservableProperty] private string _globalSearchQuery = string.Empty;
    [ObservableProperty] private string _localDbStatus = "Local DB: SQLite (WAL)";
    [ObservableProperty] private string _lanStatus = "Offline-Ready";
    [ObservableProperty] private string _internetStatus = "Internet: Offline";
    [ObservableProperty] private string _terminalFooterStatus = $"Terminal: {Environment.MachineName}  |  Outbox: 0 Pending";
    [ObservableProperty] private string _currentUserName = "System Setup";
    [ObservableProperty] private string _currentUserRole = string.Empty;

    public ObservableCollection<NavigationGroup> NavigationGroups { get; } = new();
    public ObservableCollection<NavigationItem> NavigationItems { get; } = new();

    public event Action? SignOutRequested;

    public MainWindowViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IServiceProvider serviceProvider,
        ISystemSettingService settingService,
        IUserSession userSession,
        IAuthenticationService authenticationService,
        IAuditService auditService,
        IOrganizationService organizationService,
        IEthiopianCalendarService calendarService,
        ISyncService syncService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _serviceProvider = serviceProvider;
        _settingService = settingService;
        _userSession = userSession;
        _authenticationService = authenticationService;
        _auditService = auditService;
        _organizationService = organizationService;
        _calendarService = calendarService;
        _syncService = syncService;

        _navigationService.Navigated += OnNavigated;

        RegisterAllNavigationItems();
    }

    private void RegisterAllNavigationItems()
    {
        // Screen 02
        _allNavigationItems.Add(("CORE OPERATIONS", new NavigationItem("Overview", "Main Dashboard", "", "Screen 02 · KPIs & Alerts", PermissionKeys.OverviewView)));
        // Screen 03
        _allNavigationItems.Add(("CORE OPERATIONS", new NavigationItem("POS", "Point of Sale", "", "Screen 03 · FEFO Checkout", PermissionKeys.PosSaleCreate)));
        // Screen 14
        _allNavigationItems.Add(("CORE OPERATIONS", new NavigationItem("Sales", "Sales Returns & Refunds", "", "Screen 14 · Invoice Returns", PermissionKeys.SaleView)));

        // Screen 04
        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("Products", "Product & Medicine Catalogue", "", "Screen 04 · Master Data", PermissionKeys.ProductView)));
        // Screen 05
        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("Inventory", "Inventory & Stock", "", "Screen 05 · Ledger & Valuation", PermissionKeys.InventoryView)));
        // Screen 06
        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("BatchExpiry", "Batch & Expiry", "", "Screen 06 · FEFO & Quarantine", PermissionKeys.InventoryView)));
        // Screen 07
        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("Purchases", "Purchasing & Goods Receiving", "", "Screen 07 · PR/PO/GRN", PermissionKeys.PurchaseView)));
        // Screen 08
        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("Suppliers", "Suppliers & Accounts Payable", "", "Screen 08 · Vendors & AP", PermissionKeys.SupplierView)));
        // Screen 28
        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("StockCount", "Stock Count", "", "Screen 28 · Blind Count & Variance", PermissionKeys.InventoryAdjustRequest)));

        // Screen 09
        _allNavigationItems.Add(("CLINICAL & COMPLIANCE", new NavigationItem("Customers", "Customers & Patients", "", "Screen 09 · Profiles & Consent", PermissionKeys.CustomerView)));
        // Screen 27
        _allNavigationItems.Add(("CLINICAL & COMPLIANCE", new NavigationItem("Prescriptions", "Prescription & Dispensing", "", "Screen 27 · Rx Validation", PermissionKeys.PrescriptionView)));
        // Screen 15
        _allNavigationItems.Add(("CLINICAL & COMPLIANCE", new NavigationItem("Controlled", "Controlled Substance Register", "", "Screen 15 · Immutable Ledger", PermissionKeys.ControlledDispense)));

        // Screen 13
        _allNavigationItems.Add(("FINANCE & ANALYTICS", new NavigationItem("Cash", "Shift & Cash Reconciliation", "", "Screen 13 · Blind Count & Z", PermissionKeys.CashView)));
        // Screen 10
        _allNavigationItems.Add(("FINANCE & ANALYTICS", new NavigationItem("Reports", "Reports & Analytics", "", "Screen 10 · Reports & Exports", PermissionKeys.ReportView)));
        // Screen 23
        _allNavigationItems.Add(("FINANCE & ANALYTICS", new NavigationItem("ConsolidatedFinancials", "Consolidated Financials", "", "Screen 23 · Chain P&L/VAT", PermissionKeys.ReportView)));
        _allNavigationItems.Add(("FINANCE & ANALYTICS", new NavigationItem("Notifications", "Alerts & Tasks", "", "Operational Alerts", PermissionKeys.NotificationView)));

        // Screen 19
        _allNavigationItems.Add(("HQ & MULTI-BRANCH", new NavigationItem("AdminOverview", "Admin & Executive Overview", "", "Screen 19 · Chain KPIs", PermissionKeys.OverviewView)));
        // Screen 20
        _allNavigationItems.Add(("HQ & MULTI-BRANCH", new NavigationItem("BranchesHealth", "Branches & Health", "", "Screen 20 · Devices & Sync", PermissionKeys.SettingsManage)));
        // Screen 21
        _allNavigationItems.Add(("HQ & MULTI-BRANCH", new NavigationItem("CentralInventory", "Central Inventory Visibility", "", "Screen 21 · Chain Matrix", PermissionKeys.InventoryView)));
        // Screen 22
        _allNavigationItems.Add(("HQ & MULTI-BRANCH", new NavigationItem("Transfers", "Branch Stock Transfers", "", "Screen 22 · In-Transit", PermissionKeys.TransferView)));
        // Screen 12
        _allNavigationItems.Add(("HQ & MULTI-BRANCH", new NavigationItem("SyncCenter", "Synchronization Center", "", "Screen 12 · Outbox & Conflicts", PermissionKeys.SettingsManage)));

        // Screen 24
        _allNavigationItems.Add(("SYSTEM & ADMIN", new NavigationItem("Administration", "Users & Roles", "", "Screen 24 · Users & Roles", PermissionKeys.UserView)));
        // Screen 16
        _allNavigationItems.Add(("SYSTEM & ADMIN", new NavigationItem("AuditLogs", "Audit Logs", "", "Screen 16 · Immutable Audit", PermissionKeys.AuditView)));
        // Screen 17
        _allNavigationItems.Add(("SYSTEM & ADMIN", new NavigationItem("BackupRestore", "Backup & Restore", "", "Screen 17 · Verified Backups", PermissionKeys.SettingsManage)));
        // Screen 18
        _allNavigationItems.Add(("SYSTEM & ADMIN", new NavigationItem("LabelDesigner", "Barcode & Shelf Label Designer", "", "Screen 18 · ZPL/EPL Labels", PermissionKeys.ProductView)));
        // Screen 25
        _allNavigationItems.Add(("SYSTEM & ADMIN", new NavigationItem("Integrations", "API & Integrations", "", "Screen 25 · Connectors", PermissionKeys.SettingsManage)));
        // Screen 26
        _allNavigationItems.Add(("SYSTEM & ADMIN", new NavigationItem("ImportExport", "Data Import & Export", "", "Screen 26 · CSV/XLSX Dry-Run", PermissionKeys.ProductCreate)));
        // Screen 11
        _allNavigationItems.Add(("SYSTEM & ADMIN", new NavigationItem("Settings", "Settings & Configuration", "", "Screen 11 · Org/Tax/Devices", PermissionKeys.SettingsManage)));
    }

    public override async Task InitializeAsync()
    {
        CurrencyCode = await _settingService.GetValueAsync("Localization.DefaultCurrency", "ETB");
        var calendar = await _settingService.GetValueAsync("Localization.DefaultCalendar", "Gregorian");
        CalendarMode = calendar.StartsWith("Eth", StringComparison.OrdinalIgnoreCase) ? "EC" : "GC";
        CurrentDateDisplay = _calendarService.FormatDate(DateTime.Now, CalendarMode);

        var branches = await _organizationService.GetBranchesAsync();
        if (branches.Count > 0)
        {
            BranchContext = branches[0].Name;
            var registers = await _organizationService.GetCashRegistersAsync(branches[0].Id);
            if (registers.Count > 0)
            {
                RegisterContext = registers[0].Name;
            }
        }

        var outbox = await _syncService.GetOutboxEventsAsync();
        var pendingCount = outbox.Count(e => e.Status == "Pending");
        TerminalFooterStatus = $"Terminal: {Environment.MachineName}  |  Local SQLite (WAL)  |  Outbox: {pendingCount} Pending";

        RefreshSessionContext();

        if (NavigationItems.Count > 0)
        {
            await NavigateAsync(NavigationItems[0]);
        }
    }

    private void RefreshSessionContext()
    {
        if (_userSession.IsAuthenticated)
        {
            CurrentUserName = _userSession.CurrentUser.FullName;
            CurrentUserRole = _userSession.CurrentUser.Roles.FirstOrDefault() ?? "User";
        }
        else
        {
            CurrentUserName = "Guest";
            CurrentUserRole = "Unauthenticated";
        }

        NavigationItems.Clear();
        NavigationGroups.Clear();

        var groupMap = new Dictionary<string, NavigationGroup>(StringComparer.OrdinalIgnoreCase);

        foreach (var (groupName, item) in _allNavigationItems)
        {
            var allowed = _userSession.HasPermission(item.RequiredPermission) ||
                          (item.Key == "Administration" && (_userSession.HasPermission(PermissionKeys.UserRoleManage) || _userSession.HasPermission(PermissionKeys.AuditView))) ||
                          (item.Key == "AuditLogs" && _userSession.HasPermission(PermissionKeys.AuditView));
            if (!allowed) continue;

            NavigationItems.Add(item);

            if (!groupMap.TryGetValue(groupName, out var group))
            {
                group = new NavigationGroup(groupName, isExpanded: true);
                groupMap[groupName] = group;
                NavigationGroups.Add(group);
            }
            group.Items.Add(item);
        }
    }

    [RelayCommand]
    private void ToggleSidebar() => SetSidebarExpanded(!IsSidebarExpanded);

    public void SetSidebarExpanded(bool expanded)
    {
        IsSidebarExpanded = expanded;
        SidebarWidth = expanded ? 244 : 68;
    }

    [RelayCommand]
    private void ExpandAllGroups()
    {
        foreach (var g in NavigationGroups) g.IsExpanded = true;
    }

    [RelayCommand]
    private void CollapseAllGroups()
    {
        foreach (var g in NavigationGroups) g.IsExpanded = false;
    }

    [RelayCommand]
    private async Task ToggleCalendarModeAsync()
    {
        CalendarMode = CalendarMode == "GC" ? "EC" : "GC";
        CurrentDateDisplay = _calendarService.FormatDate(DateTime.Now, CalendarMode);
        var fullName = CalendarMode == "EC" ? "Ethiopian" : "Gregorian";
        await _settingService.SetValueAsync("Localization.DefaultCalendar", fullName, "Localization");
    }

    [RelayCommand]
    public async Task NavigateByKeyAsync(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        var target = NavigationItems.FirstOrDefault(i => string.Equals(i.Key, key, StringComparison.OrdinalIgnoreCase));
        if (target is not null)
        {
            await NavigateAsync(target);
        }
    }

    [RelayCommand]
    private async Task NavigateAsync(NavigationItem? item)
    {
        if (item is null) return;

        foreach (var nav in NavigationItems)
        {
            nav.IsSelected = nav == item;
        }

        ViewModelBase targetVm = item.Key switch
        {
            "Overview" => _serviceProvider.GetRequiredService<OverviewViewModel>(),
            "POS" => _serviceProvider.GetRequiredService<PosViewModel>(),
            "Sales" => _serviceProvider.GetRequiredService<SalesViewModel>(),
            "Products" => _serviceProvider.GetRequiredService<ProductsViewModel>(),
            "Inventory" => _serviceProvider.GetRequiredService<InventoryViewModel>(),
            "BatchExpiry" => _serviceProvider.GetRequiredService<BatchExpiryViewModel>(),
            "Purchases" => _serviceProvider.GetRequiredService<PurchasesViewModel>(),
            "Suppliers" => _serviceProvider.GetRequiredService<SuppliersViewModel>(),
            "Customers" => _serviceProvider.GetRequiredService<CustomersViewModel>(),
            "Prescriptions" => _serviceProvider.GetRequiredService<PrescriptionsViewModel>(),
            "Controlled" => _serviceProvider.GetRequiredService<ControlledRegisterViewModel>(),
            "Cash" => _serviceProvider.GetRequiredService<CashViewModel>(),
            "Reports" => _serviceProvider.GetRequiredService<ReportsViewModel>(),
            "Notifications" => _serviceProvider.GetRequiredService<NotificationsViewModel>(),
            "CentralInventory" => _serviceProvider.GetRequiredService<CentralInventoryViewModel>(),
            "Transfers" => _serviceProvider.GetRequiredService<TransfersViewModel>(),
            "SyncCenter" => _serviceProvider.GetRequiredService<SyncCenterViewModel>(),
            "Administration" => _serviceProvider.GetRequiredService<AdministrationViewModel>(),
            "LabelDesigner" => _serviceProvider.GetRequiredService<LabelDesignerViewModel>(),
            "Integrations" => _serviceProvider.GetRequiredService<IntegrationsViewModel>(),
            "ImportExport" => _serviceProvider.GetRequiredService<ImportExportViewModel>(),
            "Settings" => _serviceProvider.GetRequiredService<SettingsViewModel>(),
            "AuditLogs" => _serviceProvider.GetRequiredService<AuditLogsViewModel>(),
            "BackupRestore" => _serviceProvider.GetRequiredService<BackupRestoreViewModel>(),
            "BranchesHealth" => _serviceProvider.GetRequiredService<BranchesHealthViewModel>(),
            "AdminOverview" => _serviceProvider.GetRequiredService<AdminOverviewViewModel>(),
            "ConsolidatedFinancials" => _serviceProvider.GetRequiredService<ConsolidatedFinancialsViewModel>(),
            "StockCount" => _serviceProvider.GetRequiredService<StockCountViewModel>(),
            _ => new ModulePlaceholderViewModel(item.Title, item.PhaseNote, item.PhaseNote)
        };

        await _navigationService.NavigateToAsync(targetVm, item.Title, $"Pharmacy / {item.Title}");
    }

    [RelayCommand]
    private void ChangePassword()
    {
        if (!_userSession.IsAuthenticated) return;

        var dialog = new ChangePasswordDialog(_authenticationService, _userSession.CurrentUser.UserId)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            _dialogService.ShowInfo("Password Updated", "Your password has been changed successfully.");
        }
    }

    [RelayCommand]
    private async Task SignOutAsync()
    {
        if (!_dialogService.Confirm("Sign Out", "Are you sure you want to sign out of the current session?", "Sign Out"))
        {
            return;
        }

        if (_userSession.IsAuthenticated)
        {
            await _auditService.LogAsync("Logout", "User", _userSession.CurrentUser.UserId.ToString(), reason: "User signed out");
        }

        _userSession.SignOut();
        SignOutRequested?.Invoke();
    }

    [RelayCommand]
    private async Task ShowNotificationsAsync()
    {
        var notifItem = NavigationItems.FirstOrDefault(i => i.Key == "Notifications");
        if (notifItem is not null)
        {
            await NavigateAsync(notifItem);
        }
    }

    private void OnNavigated()
    {
        CurrentViewModel = _navigationService.CurrentViewModel;
        PageTitle = _navigationService.CurrentTitle;
        Breadcrumb = _navigationService.CurrentBreadcrumb;
    }
}
