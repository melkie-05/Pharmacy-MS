using System;
using Pharmacy.Contracts.Auth;

namespace Pharmacy.Application.Abstractions
{
    public interface IUserSession
    {
        bool IsAuthenticated { get; }
        UserSessionDto CurrentUser { get; }
        event Action SessionChanged;

        void SignIn(UserSessionDto session);
        void SignOut();
        bool HasPermission(string permissionKey);
    }
}
