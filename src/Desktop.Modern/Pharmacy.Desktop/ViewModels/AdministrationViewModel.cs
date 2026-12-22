using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Security;
using Pharmacy.Contracts.Auth;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class SelectableRoleItem : ObservableObject
{
    public Guid RoleId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;

    [ObservableProperty]
    private bool _isSelected;
}

public sealed partial class SelectablePermissionItem : ObservableObject
{
    public Guid PermissionId { get; init; }
    public string Key { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Module { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;

    [ObservableProperty]
    private bool _isGranted;
}

public sealed partial class AdministrationViewModel : ViewModelBase
{
    private readonly IUserManagementService _userManagementService;
    private readonly IAuthenticationService _authenticationService;
    private readonly IAuditService _auditService;
    private readonly IUserSession _userSession;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private int _selectedTabIndex;

    // Users Tab
    [ObservableProperty]
    private string _userSearchQuery = string.Empty;

    [ObservableProperty]
    private UserSummaryDto? _selectedUser;

    [ObservableProperty]
    private bool _isEditingUser;

    [ObservableProperty]
    private Guid? _editingUserId;

    [ObservableProperty]
    private string _editUsername = string.Empty;

    [ObservableProperty]
    private string _editFullName = string.Empty;

    [ObservableProperty]
    private string _editEmail = string.Empty;

    [ObservableProperty]
    private string _editPhone = string.Empty;

    [ObservableProperty]
    private string _editInitialPassword = string.Empty;

    [ObservableProperty]
    private bool _editIsActive = true;

    [ObservableProperty]
    private bool _editMustChangePassword;

    [ObservableProperty]
    private string _userFormError = string.Empty;

    // Roles & Permissions Tab
    [ObservableProperty]
    private RoleDto? _selectedRole;

    [ObservableProperty]
    private string _permissionChangeReason = string.Empty;

    // Audit Tab
    [ObservableProperty]
    private string _auditSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedAuditAction = "All";

    public ObservableCollection<UserSummaryDto> Users { get; } = new();
    public ObservableCollection<SelectableRoleItem> EditableUserRoles { get; } = new();
    public ObservableCollection<RoleDto> Roles { get; } = new();
    public ObservableCollection<SelectablePermissionItem> RolePermissions { get; } = new();
    public ObservableCollection<AuditLog> AuditLogs { get; } = new();
    public ObservableCollection<string> AuditActionFilters { get; } = new()
    {
        "All",
        "LoginSucceeded",
        "LoginFailed",
        "AccountLocked",
        "PasswordChanged",
        "PasswordReset",
        "UserCreated",
        "UserUpdated",
        "UserActivated",
        "UserDeactivated",
        "UserUnlocked",
        "RolePermissionsUpdated"
    };

    public bool CanManageUsers => _userSession.HasPermission(PermissionKeys.UserManage);
    public bool CanManageRoles => _userSession.HasPermission(PermissionKeys.UserRoleManage);
    public bool CanViewAudit => _userSession.HasPermission(PermissionKeys.AuditView);

    public AdministrationViewModel(
        IUserManagementService userManagementService,
        IAuthenticationService authenticationService,
        IAuditService auditService,
        IUserSession userSession,
        IDialogService dialogService)
    {
        _userManagementService = userManagementService;
        _authenticationService = authenticationService;
        _auditService = auditService;
        _userSession = userSession;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync()
    {
        await LoadRolesAndPermissionsAsync();
        await LoadUsersAsync();
        if (CanViewAudit)
        {
            await LoadAuditLogsAsync();
        }
    }

    [RelayCommand]
    private async Task LoadUsersAsync()
    {
        var items = await _userManagementService.GetUsersAsync(UserSearchQuery);
        Users.Clear();
        foreach (var item in items)
        {
            Users.Add(item);
        }
    }

    [RelayCommand]
    private void BeginNewUser()
    {
        if (!CanManageUsers)
        {
            _dialogService.ShowError("Access Denied", "You do not have permission to create users.");
            return;
        }

        EditingUserId = null;
        EditUsername = string.Empty;
        EditFullName = string.Empty;
        EditEmail = string.Empty;
        EditPhone = string.Empty;
        EditInitialPassword = string.Empty;
        EditIsActive = true;
        EditMustChangePassword = true;
        UserFormError = string.Empty;

        EditableUserRoles.Clear();
        foreach (var role in Roles)
        {
            EditableUserRoles.Add(new SelectableRoleItem
            {
                RoleId = role.Id,
                Name = role.Name,
                Description = role.Description,
                IsSelected = false
            });
        }

        IsEditingUser = true;
    }

    [RelayCommand]
    private void BeginEditUser(UserSummaryDto? user)
    {
        if (user is null) return;
        if (!CanManageUsers)
        {
            _dialogService.ShowError("Access Denied", "You do not have permission to edit users.");
            return;
        }

        EditingUserId = user.Id;
        EditUsername = user.Username;
        EditFullName = user.FullName;
        EditEmail = user.Email;
        EditPhone = user.Phone;
        EditInitialPassword = string.Empty;
        EditIsActive = user.IsActive;
        EditMustChangePassword = user.MustChangePassword;
        UserFormError = string.Empty;

        EditableUserRoles.Clear();
        foreach (var role in Roles)
        {
            EditableUserRoles.Add(new SelectableRoleItem
            {
                RoleId = role.Id,
                Name = role.Name,
                Description = role.Description,
                IsSelected = user.RoleIds.Contains(role.Id)
            });
        }

        IsEditingUser = true;
    }

    [RelayCommand]
    private void CancelEditUser()
    {
        IsEditingUser = false;
        UserFormError = string.Empty;
    }

    [RelayCommand]
    private async Task SaveUserAsync()
    {
        UserFormError = string.Empty;
        var selectedRoleIds = EditableUserRoles.Where(r => r.IsSelected).Select(r => r.RoleId).ToList();

        var request = new SaveUserRequest
        {
            Id = EditingUserId,
            Username = EditUsername,
            FullName = EditFullName,
            Email = EditEmail,
            Phone = EditPhone,
            InitialPassword = EditInitialPassword,
            IsActive = EditIsActive,
            MustChangePassword = EditMustChangePassword,
            RoleIds = selectedRoleIds
        };

        var (succeeded, error, _) = await _userManagementService.SaveUserAsync(request);
        if (!succeeded)
        {
            UserFormError = error;
            return;
        }

        IsEditingUser = false;
        await LoadUsersAsync();
        await LoadAuditLogsAsync();
    }

    [RelayCommand]
    private async Task ToggleUserActiveAsync(UserSummaryDto? user)
    {
        if (user is null || !CanManageUsers) return;

        var targetState = !user.IsActive;
        var actionLabel = targetState ? "Activate" : "Deactivate";
        if (!_dialogService.Confirm($"{actionLabel} User", $"Are you sure you want to {actionLabel.ToLowerInvariant()} '{user.Username}'?", actionLabel, !targetState))
        {
            return;
        }

        var (succeeded, error) = await _userManagementService.SetUserActiveAsync(user.Id, targetState, $"{actionLabel}d by {_userSession.CurrentUser.Username}");
        if (!succeeded)
        {
            _dialogService.ShowError("Operation Failed", error);
            return;
        }

        await LoadUsersAsync();
        await LoadAuditLogsAsync();
    }

    [RelayCommand]
    private async Task UnlockUserAsync(UserSummaryDto? user)
    {
        if (user is null || !CanManageUsers) return;

        var (succeeded, error) = await _userManagementService.UnlockUserAsync(user.Id, $"Unlocked by {_userSession.CurrentUser.Username}");
        if (!succeeded)
        {
            _dialogService.ShowError("Unlock Failed", error);
            return;
        }

        _dialogService.ShowInfo("Account Unlocked", $"Account '{user.Username}' has been unlocked.");
        await LoadUsersAsync();
        await LoadAuditLogsAsync();
    }

    [RelayCommand]
    private async Task ResetUserPasswordAsync(UserSummaryDto? user)
    {
        if (user is null || !CanManageUsers) return;

        if (!_dialogService.Confirm(
                "Reset Password",
                $"Reset password for '{user.Username}' to temporary password 'TempPass@1234'? The user will be required to change it on next sign-in.",
                "Reset Password",
                isDestructive: true))
        {
            return;
        }

        var (succeeded, error) = await _authenticationService.ResetPasswordAsync(
            user.Id,
            "TempPass@1234",
            _userSession.CurrentUser.UserId,
            $"Reset by {_userSession.CurrentUser.Username}");

        if (!succeeded)
        {
            _dialogService.ShowError("Reset Failed", error);
            return;
        }

        _dialogService.ShowInfo("Password Reset", $"Temporary password for '{user.Username}' is: TempPass@1234");
        await LoadUsersAsync();
        await LoadAuditLogsAsync();
    }

    private async Task LoadRolesAndPermissionsAsync()
    {
        var roles = await _userManagementService.GetRolesAsync();
        var perms = await _userManagementService.GetPermissionsAsync();

        Roles.Clear();
        foreach (var r in roles)
        {
            Roles.Add(r);
        }

        RolePermissions.Clear();
        foreach (var p in perms)
        {
            RolePermissions.Add(new SelectablePermissionItem
            {
                PermissionId = p.Id,
                Key = p.Key,
                Name = p.Name,
                Module = p.Module,
                Description = p.Description,
                IsGranted = false
            });
        }

        if (Roles.Count > 0)
        {
            SelectedRole = Roles[0];
        }
    }

    partial void OnSelectedRoleChanged(RoleDto? value)
    {
        if (value is null) return;
        foreach (var perm in RolePermissions)
        {
            perm.IsGranted = value.PermissionIds.Contains(perm.PermissionId);
        }
    }

    [RelayCommand]
    private async Task SaveRolePermissionsAsync()
    {
        if (SelectedRole is null) return;
        if (!CanManageRoles)
        {
            _dialogService.ShowError("Access Denied", "You do not have permission to modify role permissions.");
            return;
        }

        var grantedIds = RolePermissions.Where(p => p.IsGranted).Select(p => p.PermissionId).ToList();
        var reason = string.IsNullOrWhiteSpace(PermissionChangeReason)
            ? $"Updated by {_userSession.CurrentUser.Username}"
            : PermissionChangeReason.Trim();

        var (succeeded, error) = await _userManagementService.UpdateRolePermissionsAsync(SelectedRole.Id, grantedIds, reason);
        if (!succeeded)
        {
            _dialogService.ShowError("Update Failed", error);
            return;
        }

        PermissionChangeReason = string.Empty;
        _dialogService.ShowInfo("Permissions Saved", $"Permissions for '{SelectedRole.Name}' have been updated and audited.");

        var selectedId = SelectedRole.Id;
        await LoadRolesAndPermissionsAsync();
        SelectedRole = Roles.FirstOrDefault(r => r.Id == selectedId);
        await LoadAuditLogsAsync();
    }

    [RelayCommand]
    private async Task LoadAuditLogsAsync()
    {
        if (!CanViewAudit) return;

        var logs = await _auditService.GetLogsAsync(AuditSearchQuery, SelectedAuditAction, 250);
        AuditLogs.Clear();
        foreach (var log in logs)
        {
            AuditLogs.Add(log);
        }
    }
}
