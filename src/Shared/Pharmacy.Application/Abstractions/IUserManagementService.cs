using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pharmacy.Contracts.Auth;

namespace Pharmacy.Application.Abstractions
{
    public interface IUserManagementService
    {
        Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync(string search = null, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error, Guid? UserId)> SaveUserAsync(SaveUserRequest request, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> SetUserActiveAsync(Guid userId, bool isActive, string reason, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> UnlockUserAsync(Guid userId, string reason, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> UpdateRolePermissionsAsync(Guid roleId, IReadOnlyList<Guid> permissionIds, string reason, CancellationToken cancellationToken = default);
    }
}
