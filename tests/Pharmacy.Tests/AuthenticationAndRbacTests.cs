using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Auth;
using Pharmacy.Infrastructure;

namespace Pharmacy.Tests;

public sealed class AuthenticationAndRbacTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public AuthenticationAndRbacTests()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"pms_test_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddPharmacyInfrastructure(_tempDbPath);
        _provider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _provider.Dispose();
        if (File.Exists(_tempDbPath))
        {
            try { File.Delete(_tempDbPath); } catch { }
        }
    }

    [Fact]
    public void PasswordHasher_HashesAndVerifiesCorrectly()
    {
        var hasher = _provider.GetRequiredService<IPasswordHasher>();
        var hash = hasher.HashPassword("StrongPass@2026");

        Assert.True(hasher.VerifyPassword("StrongPass@2026", hash));
        Assert.False(hasher.VerifyPassword("WrongPass", hash));
    }

    [Fact]
    public async Task DatabaseInitializer_SeedsTenRolesAndAdminUser()
    {
        using var scope = _provider.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
        await initializer.InitializeAsync();

        var userMgmt = scope.ServiceProvider.GetRequiredService<IUserManagementService>();
        var roles = await userMgmt.GetRolesAsync();
        var users = await userMgmt.GetUsersAsync();

        Assert.Equal(10, roles.Count);
        Assert.Contains(users, u => u.Username == "admin" && u.IsActive);
    }

    [Fact]
    public async Task AuthenticationService_ValidLoginSucceeds_AndRecordsAudit()
    {
        using var scope = _provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();

        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        var audit = scope.ServiceProvider.GetRequiredService<IAuditService>();

        var result = await auth.AuthenticateAsync("admin", "Admin@1234");

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Session);
        Assert.Equal("admin", result.Session.Username);
        Assert.NotEmpty(result.Session.Permissions);

        var logs = await audit.GetLogsAsync(actionFilter: "LoginSucceeded");
        Assert.NotEmpty(logs);
    }

    [Fact]
    public async Task AuthenticationService_LocksOutAfterFiveFailedAttempts()
    {
        using var scope = _provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();

        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();

        for (var i = 0; i < 4; i++)
        {
            var fail = await auth.AuthenticateAsync("admin", "WrongPassword!");
            Assert.False(fail.Succeeded);
            Assert.False(fail.IsLockedOut);
        }

        var fifthFail = await auth.AuthenticateAsync("admin", "WrongPassword!");
        Assert.False(fifthFail.Succeeded);
        Assert.True(fifthFail.IsLockedOut);

        // Even with the right password, locked account cannot sign in
        var blocked = await auth.AuthenticateAsync("admin", "Admin@1234");
        Assert.False(blocked.Succeeded);
        Assert.True(blocked.IsLockedOut);
    }

    [Fact]
    public async Task UserManagement_CreatesUser_AndPreventsDuplicateUsername()
    {
        using var scope = _provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();

        var userMgmt = scope.ServiceProvider.GetRequiredService<IUserManagementService>();
        var roles = await userMgmt.GetRolesAsync();
        var cashierRole = roles.First(r => r.Code == "CASHIER");

        var createResult = await userMgmt.SaveUserAsync(new SaveUserRequest
        {
            Username = "cashier1",
            FullName = "Mekdes Alemu",
            Email = "mekdes@pharmacy.local",
            InitialPassword = "Cashier@123",
            IsActive = true,
            RoleIds = new[] { cashierRole.Id }
        });

        Assert.True(createResult.Succeeded);
        Assert.NotNull(createResult.UserId);

        var duplicateResult = await userMgmt.SaveUserAsync(new SaveUserRequest
        {
            Username = "CASHIER1",
            FullName = "Duplicate User",
            InitialPassword = "Cashier@123",
            IsActive = true,
            RoleIds = new[] { cashierRole.Id }
        });

        Assert.False(duplicateResult.Succeeded);
    }
}
