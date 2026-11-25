using System.Globalization;
using System.Security.Cryptography;
using Foundation.Access.Abstractions;
using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace M2K.Infrastructure.Identity;

public sealed class AdminPasswordSecurityService(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IPasswordHasher passwordHasher,
    IAdminPasswordOtpSender otpSender,
    IClock clock,
    ILogger<AdminPasswordSecurityService> logger) : IAdminPasswordSecurityService
{
    private const int OtpIterations = 100_000;
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan RequestCooldown = TimeSpan.FromMinutes(1);

    public async Task<OperationResult<AdminPasswordOtpRequestResult>> RequestOtpAsync(CancellationToken cancellationToken)
    {
        var account = await GetPlatformAdminAsync(cancellationToken);
        if (account is null) return OperationResult<AdminPasswordOtpRequestResult>.Failure(Forbidden());

        var now = new DateTimeOffset(clock.UtcNow, TimeSpan.Zero);
        var pending = await db.AdminPasswordResetCodes
            .Where(x => x.AccountId == account.Id && !x.IsUsed)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        if (pending.Count > 0 && pending[0].CreatedAtUtc > now - RequestCooldown)
        {
            return OperationResult<AdminPasswordOtpRequestResult>.Failure(
                OperationError.Conflict("Aguarde um minuto antes de solicitar outro código."));
        }

        foreach (var oldCode in pending) oldCode.Invalidate(now);

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString(CultureInfo.InvariantCulture);
        var salt = RandomNumberGenerator.GetBytes(16);
        var challenge = new AdminPasswordResetCode
        {
            AccountId = account.Id,
            CodeHash = Convert.ToBase64String(HashCode(code, salt)),
            CodeSalt = Convert.ToBase64String(salt),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.Add(OtpLifetime)
        };
        db.AdminPasswordResetCodes.Add(challenge);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await otpSender.SendAsync(account.Email, code, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            challenge.Invalidate(new DateTimeOffset(clock.UtcNow, TimeSpan.Zero));
            await db.SaveChangesAsync(cancellationToken);
            logger.LogError(ex, "Admin password OTP delivery failed for account {AccountId}", account.Id);
            return OperationResult<AdminPasswordOtpRequestResult>.Failure(
                new OperationError("service_unavailable", "Não foi possível enviar o código. Tente novamente mais tarde."));
        }

        return OperationResult<AdminPasswordOtpRequestResult>.Success(
            new AdminPasswordOtpRequestResult("Código enviado ao e-mail da conta administrativa.", challenge.ExpiresAtUtc));
    }

    public async Task<OperationResult<ChangeAdminPasswordResult>> ChangePasswordAsync(
        ChangeAdminPasswordRequest request, CancellationToken cancellationToken)
    {
        var account = await GetPlatformAdminAsync(cancellationToken);
        if (account is null) return OperationResult<ChangeAdminPasswordResult>.Failure(Forbidden());

        if (request is null || request.Code is null || request.Code.Length != 6 || !request.Code.All(char.IsAsciiDigit))
        {
            return OperationResult<ChangeAdminPasswordResult>.Failure(OperationError.Validation("Informe um código numérico de 6 dígitos."));
        }

        if (!IsStrongPassword(request.NewPassword))
        {
            return OperationResult<ChangeAdminPasswordResult>.Failure(OperationError.Validation(
                "A nova senha deve ter ao menos 12 caracteres, maiúscula, minúscula, número e símbolo."));
        }

        var now = new DateTimeOffset(clock.UtcNow, TimeSpan.Zero);
        var challenge = await db.AdminPasswordResetCodes
            .Where(x => x.AccountId == account.Id)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (challenge is null || !challenge.IsAvailable(now))
        {
            return OperationResult<ChangeAdminPasswordResult>.Failure(OperationError.Validation("Código inválido ou expirado."));
        }

        var actualHash = HashCode(request.Code, Convert.FromBase64String(challenge.CodeSalt));
        var expectedHash = Convert.FromBase64String(challenge.CodeHash);
        if (!CryptographicOperations.FixedTimeEquals(actualHash, expectedHash))
        {
            challenge.RegisterFailedAttempt(now);
            try { await db.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException) { return OperationResult<ChangeAdminPasswordResult>.Failure(OperationError.Conflict("Código já processado. Solicite outro.")); }
            return OperationResult<ChangeAdminPasswordResult>.Failure(OperationError.Validation("Código inválido ou expirado."));
        }

        var password = passwordHasher.HashPassword(request.NewPassword);
        account.PasswordHash = password.HashBase64;
        account.PasswordSalt = password.SaltBase64;
        account.PasswordIterations = password.Iterations;
        account.SecurityStamp = Guid.NewGuid().ToString("N");
        challenge.Invalidate(now);

        var sessions = await db.Sessions.Where(x => x.AccountId == account.Id && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var session in sessions) session.Revoke();

        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return OperationResult<ChangeAdminPasswordResult>.Failure(OperationError.Conflict("Código já processado. Solicite outro.")); }

        logger.LogInformation("Platform administrator password changed for account {AccountId}; {SessionCount} sessions revoked", account.Id, sessions.Count);
        return OperationResult<ChangeAdminPasswordResult>.Success(
            new ChangeAdminPasswordResult("Senha alterada. Entre novamente com a nova senha."));
    }

    private async Task<Account?> GetPlatformAdminAsync(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(currentUser.UserId, out var accountId)) return null;
        return await db.Accounts.FirstOrDefaultAsync(
            x => x.Id == accountId && x.PlatformRole == Foundation.Access.Accounts.PlatformAccessRole.PlatformAdmin && x.Status == Foundation.Access.Accounts.AccountStatus.Active,
            cancellationToken);
    }

    private static OperationError Forbidden() => new("forbidden", "Apenas o administrador da plataforma pode alterar esta senha.");

    private static bool IsStrongPassword(string? password) =>
        password is { Length: >= 12 } && password.Any(char.IsUpper) && password.Any(char.IsLower) &&
        password.Any(char.IsDigit) && password.Any(c => !char.IsLetterOrDigit(c));

    private static byte[] HashCode(string code, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(code, salt, OtpIterations, HashAlgorithmName.SHA256, 32);
}
