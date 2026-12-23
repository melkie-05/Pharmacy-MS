using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class LoginViewModel : ViewModelBase
{
    private readonly IAuthenticationService _authenticationService;
    private readonly IUserSession _userSession;
    private readonly IOrganizationService _organizationService;
    private readonly IEthiopianCalendarService _calendarService;

    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private bool _isPasswordVisible;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private bool _hasError;

    // SRS Screen 01 additions (shift unlock context)
    [ObservableProperty] private string _terminalId = Environment.MachineName;
    [ObservableProperty] private string _selectedBranch = "Main Branch";
    [ObservableProperty] private string _selectedRegister = "Register 01";
    [ObservableProperty] private string _openingFloat = "0.00";
    [ObservableProperty] private string _calendarMode = "GC";
    [ObservableProperty] private string _currentDateDisplay = DateTime.Now.ToString("dd MMM yyyy");
    [ObservableProperty] private string _dbHealth = "Local DB: Healthy (SQLite WAL)";
    [ObservableProperty] private string _printerHealth = "Receipt / A4 Print Engine: Ready";
    [ObservableProperty] private string _scannerHealth = "Barcode Scanner (USB/HID): Ready";
    public System.Collections.ObjectModel.ObservableCollection<string> Branches { get; } = new();
    public System.Collections.ObjectModel.ObservableCollection<string> Registers { get; } = new();

    public event Action? LoginSucceeded;

    public LoginViewModel(IAuthenticationService authenticationService, IUserSession userSession, IOrganizationService organizationService, IEthiopianCalendarService calendarService)
    {
        _authenticationService = authenticationService;
        _userSession = userSession;
        _organizationService = organizationService;
        _calendarService = calendarService;
    }

    public override async Task InitializeAsync()
    {
        try
        {
            var branches = await _organizationService.GetBranchesAsync();
            Branches.Clear();
            foreach (var b in branches) Branches.Add(b.Name);
            if (Branches.Count > 0) SelectedBranch = Branches[0];
            var branchId = branches.FirstOrDefault()?.Id ?? Guid.Empty;
            var regs = await _organizationService.GetCashRegistersAsync(branchId);
            Registers.Clear();
            foreach (var r in regs) Registers.Add(r.Name);
            if (Registers.Count > 0) SelectedRegister = Registers[0];
        }
        catch { /* login must still work if org not loaded */ }
        UpdateDateDisplay();
    }

    [RelayCommand]
    private void TogglePasswordVisibility() => IsPasswordVisible = !IsPasswordVisible;

    [RelayCommand]
    private void ToggleCalendarMode()
    {
        CalendarMode = CalendarMode == "GC" ? "EC" : "GC";
        UpdateDateDisplay();
    }

    private void UpdateDateDisplay()
    {
        CurrentDateDisplay = CalendarMode == "EC"
            ? _calendarService.FormatDate(DateTime.Now, "EC")
            : DateTime.Now.ToString("dd MMM yyyy (GC)");
    }

    [RelayCommand]
    private async Task SignInAsync()
    {
        HasError = false;
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Please enter both username and password.";
            HasError = true;
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _authenticationService.AuthenticateAsync(Username, Password);
            if (!result.Succeeded || result.Session is null)
            {
                ErrorMessage = result.ErrorMessage;
                HasError = true;
                return;
            }

            _userSession.SignIn(result.Session);
            LoginSucceeded?.Invoke();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Sign-in failed: {ex.Message}";
            HasError = true;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
