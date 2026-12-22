using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Pharmacy.Api.Authentication;
using Pharmacy.Api.Authorization;
using Pharmacy.Api.Configuration;
using Pharmacy.Application.Security;
using Pharmacy.Contracts.Auth;
using Pharmacy.Infrastructure.Services;
using Pharmacy.Server.Infrastructure.Services;

namespace Pharmacy.Tests;

public sealed class ApiFoundationTests
{
    [Fact]
    public void JwtTokenService_GeneratesValidTokenWithRolesAndPermissions()
    {
        var opts = Options.Create(new JwtOptions
        {
            Issuer = "Pharmacy.Api",
            Audience = "Pharmacy.Clients",
            SigningKey = "TestOnlySigningKey_MustBeAtLeast32CharsLong!",
            AccessTokenMinutes = 15
        });

        var svc = new JwtTokenService(opts);
        var session = new UserSessionDto
        {
            UserId = Guid.NewGuid(),
            Username = "admin",
            FullName = "System Administrator",
            DefaultBranchId = Guid.NewGuid(),
            Roles = new[] { "System Administrator" },
            Permissions = new[] { PermissionKeys.ProductView, PermissionKeys.PosSaleCreate }
        };

        var (token, expiresAt) = svc.CreateAccessToken(session);
        Assert.True(expiresAt > DateTime.UtcNow);

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Contains(parsed.Claims, c => c.Type == "permission" && c.Value == PermissionKeys.ProductView);
        Assert.Contains(parsed.Claims, c => c.Type == "permission" && c.Value == PermissionKeys.PosSaleCreate);

        var rawRefresh = svc.GenerateRefreshToken();
        var hash1 = svc.HashRefreshToken(rawRefresh);
        var hash2 = svc.HashRefreshToken(rawRefresh);
        Assert.NotEqual(rawRefresh, hash1);
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void ServerPasswordHasher_IsCompatibleWithDesktopPasswordHasher()
    {
        var desktopHasher = new Pbkdf2PasswordHasher();
        var serverHasher = new ServerPbkdf2PasswordHasher();

        var desktopHash = desktopHasher.HashPassword("StrongPass!123");
        Assert.True(serverHasher.VerifyPassword("StrongPass!123", desktopHash));
        Assert.False(serverHasher.VerifyPassword("WrongPass", desktopHash));
    }

    [Fact]
    public async Task PermissionPolicyProvider_ResolvesDynamicPermissionPolicies()
    {
        var provider = new PermissionPolicyProvider(Options.Create(new AuthorizationOptions()));
        var policy = await provider.GetPolicyAsync($"{RequirePermissionAttribute.PolicyPrefix}{PermissionKeys.PosSaleCreate}");

        Assert.NotNull(policy);
        Assert.Contains(policy!.Requirements, r => r is PermissionRequirement pr && pr.PermissionKey == PermissionKeys.PosSaleCreate);
    }
}
