using Foundation.Access.Options;
using Foundation.Access.Security;
using Foundation.Core.Utilities;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Infrastructure.Identity;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace M2K.UnitTests.Identity;

public sealed class AdminPasswordSecurityServiceTests
{
    [Fact]
    public async Task PlatformAdmin_CanRequestCodeAndChangePassword_Once()
    {
        await using var db = TestDbContextFactory.Create();
        var account = new AccountBuilder().AsPlatformAdmin().Build();
        db.Accounts.Add(account);
        db.Sessions.Add(new UserSession
        {
            AccountId = account.Id,
            TokenHash = "test-token-hash",
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1)
        });
        await db.SaveChangesAsync();

        var hasher = new Pbkdf2PasswordHasher(new AccessModuleOptions
        {
            PasswordMinLength = 12,
            RequireUppercaseInPassword = true,
            RequireLowercaseInPassword = true,
            RequireDigitInPassword = true,
            PasswordHashIterations = 10_000
        });
        var sender = new CapturingOtpSender();
        var service = new AdminPasswordSecurityService(db, new TestCurrentUser(account.Id.ToString()),
            hasher, sender, new SystemClock(), NullLogger<AdminPasswordSecurityService>.Instance);

        var requested = await service.RequestOtpAsync(CancellationToken.None);
        Assert.True(requested.IsSuccess);
        Assert.Matches("^[0-9]{6}$", sender.Code);
        Assert.InRange(requested.Value!.ExpiresAtUtc - DateTimeOffset.UtcNow,
            TimeSpan.FromMinutes(9), TimeSpan.FromMinutes(10));

        var changed = await service.ChangePasswordAsync(
            new ChangeAdminPasswordRequest(sender.Code!, "NewStrongPassword2026!"), CancellationToken.None);
        Assert.True(changed.IsSuccess);

        var credential = new PasswordCredential
        {
            HashBase64 = account.PasswordHash,
            SaltBase64 = account.PasswordSalt,
            Iterations = account.PasswordIterations,
            UpdatedAtUtc = DateTime.UtcNow
        };
        Assert.True(hasher.Verify("NewStrongPassword2026!", credential).IsSuccess);
        Assert.True((await db.AdminPasswordResetCodes.SingleAsync()).IsUsed);
        Assert.NotNull((await db.Sessions.SingleAsync()).RevokedAtUtc);
        Assert.False((await service.ChangePasswordAsync(
            new ChangeAdminPasswordRequest(sender.Code!, "AnotherStrongPassword2026!"), CancellationToken.None)).IsSuccess);
    }

    private sealed class CapturingOtpSender : IAdminPasswordOtpSender
    {
        public string? Code { get; private set; }
        public Task SendAsync(string email, string code, CancellationToken cancellationToken)
        {
            Code = code;
            return Task.CompletedTask;
        }
    }
}
