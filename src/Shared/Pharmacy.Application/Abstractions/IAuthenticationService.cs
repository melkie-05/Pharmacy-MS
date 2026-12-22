using System;
using System.Threading;
using System.Threading.Tasks;
using Pharmacy.Contracts.Auth;

namespace Pharmacy.Application.Abstractions
{
    public interface IAuthenticationService
    {
        Task<AuthenticationResult> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> ResetPasswordAsync(Guid targetUserId, string newPassword, Guid actorUserId, string reason, CancellationToken cancellationToken = default);
    }
}
