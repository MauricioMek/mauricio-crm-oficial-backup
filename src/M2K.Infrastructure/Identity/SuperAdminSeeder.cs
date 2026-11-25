using Foundation.Access.Abstractions;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using AccountStatus = Foundation.Access.Accounts.AccountStatus;
using PlatformAccessRole = Foundation.Access.Accounts.PlatformAccessRole;

namespace M2K.Infrastructure.Identity;

/// <summary>
/// Provisions the bootstrap SuperAdmin (PlatformAdmin) from environment configuration
/// (SUPERADMIN_EMAIL / SUPERADMIN_PASSWORD). No credentials are ever hardcoded.
/// </summary>
public static class SuperAdminSeeder
{
    public const int MinPasswordLength = 12;

    public static async Task SeedAsync(
        IApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var email = configuration["SUPERADMIN_EMAIL"]?.Trim().ToLowerInvariant();
        var password = configuration["SUPERADMIN_PASSWORD"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning("SUPERADMIN_EMAIL/SUPERADMIN_PASSWORD not configured; SuperAdmin seed skipped.");
            return;
        }

        if (!email.Contains('@') || password.Length < MinPasswordLength)
        {
            logger.LogError("SuperAdmin seed skipped: invalid e-mail or password shorter than {Min} characters.", MinPasswordLength);
            return;
        }

        if (await dbContext.Accounts.AnyAsync(a => a.Email.ToLower() == email, cancellationToken))
            return;

        var cred = passwordHasher.HashPassword(password);
        dbContext.Accounts.Add(new Account(Guid.NewGuid())
        {
            Email = email,
            DisplayName = "SuperAdmin",
            Status = AccountStatus.Active,
            PlatformRole = PlatformAccessRole.PlatformAdmin,
            PasswordHash = cred.HashBase64,
            PasswordSalt = cred.SaltBase64,
            PasswordIterations = cred.Iterations,
            ActivatedAtUtc = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("SuperAdmin account provisioned.");
    }
}
