using Foundation.Access.Accounts;
using Foundation.Access.Options;
using Foundation.Access.Security;
using Foundation.Access.Tenancy;
using Foundation.Core.Utilities;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Infrastructure.Configuration;
using M2K.Infrastructure.Identity;
using M2K.Infrastructure.Multitenancy;
using M2K.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Account = M2K.Domain.Entities.Account;
using Tenant = M2K.Domain.Entities.Tenant;
using TenantMembership = M2K.Domain.Entities.TenantMembership;

namespace M2K.UnitTests.Identity;

public class AuthServiceTests
{
    private readonly Pbkdf2PasswordHasher _hasher;
    private readonly JwtTokenService _jwtService;
    private readonly SystemClock _clock;

    public AuthServiceTests()
    {
        _clock = new SystemClock();
        _hasher = new Pbkdf2PasswordHasher(new AccessModuleOptions
        {
            PasswordMinLength = 8,
            RequireUppercaseInPassword = true,
            RequireLowercaseInPassword = true,
            RequireDigitInPassword = true,
            PasswordHashIterations = 10_000
        });

        var jwtOptions = Options.Create(new JwtOptions
        {
            Issuer = "M2K.Api",
            Audience = "M2K.Client",
            SecretKey = "super_secret_test_key_with_at_least_256_bits_length_12345!",
            ExpiryMinutes = 60
        });
        _jwtService = new JwtTokenService(jwtOptions, _clock);
    }

    private ApplicationDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var tenantContext = new HttpTenantContext();
        return new ApplicationDbContext(options, tenantContext);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokenAndTenants()
    {
        await using var db = CreateInMemoryDbContext();

        var tenant = new Tenant { Name = "Clinica Alpha", Slug = "clinica-alpha" };
        db.Tenants.Add(tenant);

        var credential = _hasher.HashPassword("StrongPass123");
        var account = new Account
        {
            Email = "doctor@alpha.com",
            DisplayName = "Dr. Silva",
            Status = AccountStatus.Active,
            PasswordHash = credential.HashBase64,
            PasswordSalt = credential.SaltBase64,
            PasswordIterations = credential.Iterations
        };
        db.Accounts.Add(account);

        var membership = new TenantMembership
        {
            AccountId = account.Id,
            TenantId = tenant.Id,
            Role = TenantAccessRole.Owner,
            IsPrimary = true
        };
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();

        var authService = new AuthService(db, _hasher, _jwtService, new TestCurrentUser(account.Id.ToString()), new HttpTenantContext());

        var result = await authService.LoginAsync(new LoginRequest("doctor@alpha.com", "StrongPass123"));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.NotEmpty(result.Value.Token);
        Assert.Equal("doctor@alpha.com", result.Value.User.Email);
        Assert.NotNull(result.Value.ActiveTenant);
        Assert.Equal(tenant.Id, result.Value.ActiveTenant.Id);
        Assert.Equal("Owner", result.Value.ActiveTenant.Role);
        Assert.Single(result.Value.AvailableTenants);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorizedAndPreventsEnumeration()
    {
        await using var db = CreateInMemoryDbContext();

        var credential = _hasher.HashPassword("CorrectPass123");
        var account = new Account
        {
            Email = "user@test.com",
            DisplayName = "User Test",
            Status = AccountStatus.Active,
            PasswordHash = credential.HashBase64,
            PasswordSalt = credential.SaltBase64,
            PasswordIterations = credential.Iterations
        };
        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        var authService = new AuthService(db, _hasher, _jwtService, new TestCurrentUser(account.Id.ToString()), new HttpTenantContext());

        var resultWrongPass = await authService.LoginAsync(new LoginRequest("user@test.com", "WrongPassword999"));
        Assert.False(resultWrongPass.IsSuccess);
        Assert.Equal("unauthorized", resultWrongPass.Error!.Code);
        Assert.Equal("Credenciais inválidas.", resultWrongPass.Error.Message);

        var resultNonexistent = await authService.LoginAsync(new LoginRequest("nonexistent@test.com", "WrongPassword999"));
        Assert.False(resultNonexistent.IsSuccess);
        Assert.Equal("unauthorized", resultNonexistent.Error!.Code);
        Assert.Equal("Credenciais inválidas.", resultNonexistent.Error.Message);
    }

    [Fact]
    public async Task Login_RequestingUnauthorizedTenant_FailsWithForbidden()
    {
        await using var db = CreateInMemoryDbContext();

        var tenantA = new Tenant { Name = "Tenant A", Slug = "tenant-a" };
        var tenantB = new Tenant { Name = "Tenant B", Slug = "tenant-b" };
        db.Tenants.AddRange(tenantA, tenantB);

        var credential = _hasher.HashPassword("Pass123456");
        var account = new Account
        {
            Email = "user@a.com",
            DisplayName = "User A",
            Status = AccountStatus.Active,
            PasswordHash = credential.HashBase64,
            PasswordSalt = credential.SaltBase64,
            PasswordIterations = credential.Iterations
        };
        db.Accounts.Add(account);

        // User belongs ONLY to Tenant A
        db.Memberships.Add(new TenantMembership
        {
            AccountId = account.Id,
            TenantId = tenantA.Id,
            Role = TenantAccessRole.Member,
            IsPrimary = true
        });
        await db.SaveChangesAsync();

        var authService = new AuthService(db, _hasher, _jwtService, new TestCurrentUser(account.Id.ToString()), new HttpTenantContext());

        // Attempting to login explicitly specifying Tenant B (where user has NO membership)
        var result = await authService.LoginAsync(new LoginRequest("user@a.com", "Pass123456", tenantB.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("forbidden", result.Error!.Code);
    }

    [Fact]
    public async Task Logout_RevokesUserSessionInDatabase()
    {
        await using var db = CreateInMemoryDbContext();

        var credential = _hasher.HashPassword("Password123");
        var account = new Account
        {
            Email = "logout@test.com",
            DisplayName = "Logout Test",
            Status = AccountStatus.Active,
            PasswordHash = credential.HashBase64,
            PasswordSalt = credential.SaltBase64,
            PasswordIterations = credential.Iterations
        };
        db.Accounts.Add(account);

        var tenant = new Tenant { Name = "Logout Tenant", Slug = "logout-tenant" };
        db.Tenants.Add(tenant);
        db.Memberships.Add(new TenantMembership { AccountId = account.Id, TenantId = tenant.Id, Role = TenantAccessRole.Admin });
        await db.SaveChangesAsync();

        var authService = new AuthService(db, _hasher, _jwtService, new TestCurrentUser(account.Id.ToString()), new HttpTenantContext());

        var loginResult = await authService.LoginAsync(new LoginRequest("logout@test.com", "Password123"));
        Assert.True(loginResult.IsSuccess);

        var token = loginResult.Value!.Token;
        var tokenHash = _jwtService.ComputeTokenHash(token);

        var sessionBefore = await db.Sessions.FirstOrDefaultAsync(s => s.TokenHash == tokenHash);
        Assert.NotNull(sessionBefore);
        Assert.False(sessionBefore.IsRevoked);

        // Logout
        var logoutResult = await authService.LogoutAsync(token);
        Assert.True(logoutResult.IsSuccess);

        var sessionAfter = await db.Sessions.FirstOrDefaultAsync(s => s.TokenHash == tokenHash);
        Assert.NotNull(sessionAfter);
        Assert.True(sessionAfter.IsRevoked);
    }
}

file class TestCurrentUser(string? userId = null) : ICurrentUser
{
    public string? UserId => userId;
    public string? UserName => null;
    public bool IsAuthenticated => !string.IsNullOrEmpty(userId);
}
