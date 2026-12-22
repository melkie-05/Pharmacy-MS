using System;
using System.Collections.Generic;

namespace Pharmacy.Contracts.Auth
{
    public sealed class UserSessionDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool MustChangePassword { get; set; }
        public Guid? DefaultBranchId { get; set; }
        public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> Permissions { get; set; } = Array.Empty<string>();
    }

    public sealed class AuthenticationResult
    {
        public bool Succeeded { get; set; }
        public bool IsLockedOut { get; set; }
        public DateTime? LockoutEndUtc { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public UserSessionDto Session { get; set; }
    }

    public sealed class UserSummaryDto
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool MustChangePassword { get; set; }
        public int FailedLoginAttempts { get; set; }
        public DateTime? LockoutEndUtc { get; set; }
        public DateTime? LastLoginAtUtc { get; set; }
        public IReadOnlyList<Guid> RoleIds { get; set; } = Array.Empty<Guid>();
        public string RolesDisplay { get; set; } = string.Empty;
    }

    public sealed class SaveUserRequest
    {
        public Guid? Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string InitialPassword { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public bool MustChangePassword { get; set; }
        public IReadOnlyList<Guid> RoleIds { get; set; } = Array.Empty<Guid>();
    }

    public sealed class RoleDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsSystemRole { get; set; }
        public bool IsActive { get; set; }
        public IReadOnlyList<Guid> PermissionIds { get; set; } = Array.Empty<Guid>();
    }

    public sealed class PermissionDto
    {
        public Guid Id { get; set; }
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Module { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
}
