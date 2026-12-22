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
        _allNavigationItems.Add(("CORE OPERATIONS", new NavigationItem("Overview", "Dashboard", "🏠", "Executive Overview", PermissionKeys.OverviewView)));
        _allNavigationItems.Add(("CORE OPERATIONS", new NavigationItem("POS", "Point of Sale (POS)", "🛒", "Fast Checkout", PermissionKeys.PosSaleCreate)));
        _allNavigationItems.Add(("CORE OPERATIONS", new NavigationItem("Sales", "Sales & Returns", "🧾", "Invoices & Refunds", PermissionKeys.SaleView)));

        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("Products", "Product Catalog", "💊", "Medicines & Units", PermissionKeys.ProductView)));
        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("Inventory", "Inventory & Stock", "📦", "Valuation & Ledger", PermissionKeys.InventoryView)));
        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("BatchExpiry", "Batch & Expiry", "⏰", "FEFO & Quarantine", PermissionKeys.InventoryView)));
        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("Purchases", "Purchasing & GRN", "📥", "POs & Receiving", PermissionKeys.PurchaseView)));
        _allNavigationItems.Add(("INVENTORY & SUPPLY", new NavigationItem("Suppliers", "Suppliers & AP", "🚚", "Vendors & Balances", PermissionKeys.SupplierView)));

        _allNavigationItems.Add(("CLINICAL & COMPLIANCE", new NavigationItem("Customers", "Customers & Patients", "👥", "Profiles & Consent", PermissionKeys.CustomerView)));
        _allNavigationItems.Add(("CLINICAL & COMPLIANCE", new NavigationItem("Prescriptions", "Prescriptions", "📋", "Rx & Dispensing", PermissionKeys.PrescriptionView)));
        _allNavigationItems.Add(("CLINICAL & COMPLIANCE", new NavigationItem("Controlled", "Controlled Register", "🔒", "Restricted Ledger", PermissionKeys.ControlledDispense)));

        _allNavigationItems.Add(("FINANCE & ANALYTICS", new NavigationItem("Cash", "Cash & Shifts", "💵", "Register & Expenses", PermissionKeys.CashView)));
        _allNavigationItems.Add(("FINANCE & ANALYTICS", new NavigationItem("Reports", "Reports & Exports", "📊", "Operational & Tax", PermissionKeys.ReportView)));
        _allNavigationItems.Add(("FINANCE & ANALYTICS", new NavigationItem("Notifications", "Alerts & Tasks", "🔔", "Expiry & Stock", PermissionKeys.NotificationView)));

        _allNavigationItems.Add(("HQ & MULTI-BRANCH", new NavigationItem("CentralInventory", "Central Inventory", "🌐", "Cross-Branch Matrix", PermissionKeys.InventoryView)));
        _allNavigationItems.Add(("HQ & MULTI-BRANCH", new NavigationItem("Transfers", "Stock Transfers", "🔄", "Warehouse & Branch", PermissionKeys.TransferView)));
        _allNavigationItems.Add(("HQ & MULTI-BRANCH", new NavigationItem("SyncCenter", "Sync Center", "☁", "Outbox & Cloud Sync", PermissionKeys.SettingsManage)));

        _allNavigationItems.Add(("SYSTEM & ADMIN", new NavigationItem("Administration", "Users, Roles & Audit", "🛡", "RBAC & Security", PermissionKeys.UserView)));
        _allNavigationItems.Add(("SYSTEM & ADMIN", new NavigationItem("Settings", "Settings & Backup", "⚙", "Org, Tax & Backup", PermissionKeys.SettingsManage)));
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
                          (item.Key == "Administration" && (_userSession.HasPermission(PermissionKeys.UserRoleManage) || _userSession.HasPermission(PermissionKeys.AuditView)));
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
            "Settings" => _serviceProvider.GetRequiredService<SettingsViewModel>(),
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
