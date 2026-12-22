using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Auth;

namespace Pharmacy.Infrastructure.Services;

public sealed class UserSession : IUserSession
{
    private HashSet<string> _permissions = new(StringComparer.OrdinalIgnoreCase);

    public bool IsAuthenticated { get; private set; }
    public UserSessionDto CurrentUser { get; private set; } = new();

    public event Action? SessionChanged;

    public void SignIn(UserSessionDto session)
    {
        CurrentUser = session ?? throw new ArgumentNullException(nameof(session));
        _permissions = new HashSet<string>(session.Permissions, StringComparer.OrdinalIgnoreCase);
        IsAuthenticated = true;
        SessionChanged?.Invoke();
    }

    public void SignOut()
    {
        IsAuthenticated = false;
        CurrentUser = new UserSessionDto();
        _permissions.Clear();
        SessionChanged?.Invoke();
    }

    public bool HasPermission(string permissionKey)
    {
        return IsAuthenticated && _permissions.Contains(permissionKey);
    }
}
