using Foundation.Access.Abstractions;
using Foundation.Access.Security;
using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Domain.Security;
using Microsoft.EntityFrameworkCore;
using AccountStatus = Foundation.Access.Accounts.AccountStatus;
using PlatformAccessRole = Foundation.Access.Accounts.PlatformAccessRole;
using TenantAccessRole = Foundation.Access.Tenancy.TenantAccessRole;

namespace M2K.Infrastructure.Identity;

public sealed class AuthService(
    IApplicationDbContext dbContext,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokenService,
    ICurrentUser currentUser,
    ITenantContext tenantContext) : IAuthService
{
    public async Task<OperationResult<LoginResponse>> LoginAsync(
        LoginRequest request,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return OperationResult<LoginResponse>.Failure(
                OperationError.Validation("E-mail e senha são obrigatórios."));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var account = await dbContext.Accounts
            .FirstOrDefaultAsync(a => a.Email.ToLower() == normalizedEmail, cancellationToken);

        // Prevent user enumeration by returning a generic unauthorized error
        if (account is null || !account.IsActive)
        {
            _ = passwordHasher.HashPassword(request.Password); // equalize timing for unknown accounts
            return OperationResult<LoginResponse>.Failure(
                OperationError.Unauthorized("Credenciais inválidas."));
        }

        var cred = new PasswordCredential
        {
            HashBase64 = account.PasswordHash,
            SaltBase64 = account.PasswordSalt,
            Iterations = account.PasswordIterations,
            UpdatedAtUtc = account.UpdatedAtUtc?.UtcDateTime ?? account.CreatedAtUtc.UtcDateTime
        };

        var verification = passwordHasher.Verify(request.Password, cred);
        if (!verification.IsSuccess)
        {
            return OperationResult<LoginResponse>.Failure(
                OperationError.Unauthorized("Credenciais inválidas."));
        }

        if (verification.NeedsRehash)
        {
            var rehashed = passwordHasher.HashPassword(request.Password);
            account.PasswordHash = rehashed.HashBase64;
            account.PasswordSalt = rehashed.SaltBase64;
            account.PasswordIterations = rehashed.Iterations;
        }

        // Fetch user memberships across all tenants
        var memberships = await dbContext.Memberships
            .IgnoreQueryFilters()
            .Include(m => m.Tenant)
            .Where(m => m.AccountId == account.Id && m.IsActive && m.Tenant.IsActive)
            .ToListAsync(cancellationToken);

        if (memberships.Count == 0 && !account.IsPlatformAdmin)
        {
            return OperationResult<LoginResponse>.Failure(
                OperationError.Unauthorized("O usuário não possui acesso a nenhuma empresa ativa."));
        }

        Tenant? selectedTenant = null;
        TenantMembership? selectedMembership = null;

        if (request.TenantId.HasValue)
        {
            selectedMembership = memberships.FirstOrDefault(m => m.TenantId == request.TenantId.Value);
            if (selectedMembership is null && !account.IsPlatformAdmin)
            {
                return OperationResult<LoginResponse>.Failure(
                    new OperationError("forbidden", "Acesso não autorizado ao Tenant solicitado."));
            }

            selectedTenant = selectedMembership?.Tenant 
                ?? await dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == request.TenantId.Value, cancellationToken);
        }
        else
        {
            selectedMembership = memberships.FirstOrDefault(m => m.IsPrimary) ?? memberships.FirstOrDefault();
            selectedTenant = selectedMembership?.Tenant;
        }

        var token = jwtTokenService.GenerateToken(account, selectedTenant, out var expiresAtUtc);
        var tokenHash = jwtTokenService.ComputeTokenHash(token);

        var session = new UserSession
        {
            AccountId = account.Id,
            ActiveTenantId = selectedTenant?.Id,
            TokenHash = tokenHash,
            ExpiresAtUtc = expiresAtUtc,
            IpAddress = ipAddress,
            UserAgent = userAgent
        };

        dbContext.Sessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        var availableTenants = memberships.Select(m => new TenantMembershipSummaryDto(
            m.TenantId,
            m.Tenant.Name,
            m.Tenant.Slug,
            m.Role.ToString(),
            m.IsPrimary)).ToList();

        ActiveTenantDto? activeTenantDto = null;
        var permissionsList = new List<string>();

        if (selectedTenant is not null && selectedMembership is not null)
        {
            activeTenantDto = new ActiveTenantDto(
                selectedTenant.Id,
                selectedTenant.Name,
                selectedTenant.Slug,
                selectedMembership.Role.ToString(),
                TenantAdminService.ToBranding(selectedTenant),
                selectedTenant.Plan,
                selectedTenant.EnabledModules,
                selectedTenant.WhatsappNumber);

            var permSet = RolePermissionMapper.GetEffectivePermissions(
                selectedMembership.Role,
                selectedMembership.CustomGrants,
                selectedMembership.CustomDenials);

            permissionsList.Add(selectedMembership.Role == TenantAccessRole.Owner ? "*" : selectedMembership.Role.ToString());
        }

        var userDto = new UserDto(
            account.Id,
            account.Email,
            account.DisplayName,
            account.PlatformRole.ToString());

        return OperationResult<LoginResponse>.Success(new LoginResponse(
            token,
            expiresAtUtc,
            userDto,
            activeTenantDto,
            availableTenants,
            permissionsList));
    }

    public async Task<OperationResult<CurrentUserResponse>> GetCurrentUserInfoAsync(
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || !Guid.TryParse(currentUser.UserId, out var userId))
        {
            return OperationResult<CurrentUserResponse>.Failure(
                OperationError.Unauthorized("Usuário não autenticado."));
        }

        var account = await dbContext.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == userId, cancellationToken);

        if (account is null || !account.IsActive)
        {
            return OperationResult<CurrentUserResponse>.Failure(
                OperationError.Unauthorized("Conta inativa ou não encontrada."));
        }

        var memberships = await dbContext.Memberships
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(m => m.Tenant)
            .Where(m => m.AccountId == account.Id && m.IsActive && m.Tenant.IsActive)
            .ToListAsync(cancellationToken);

        var availableTenants = memberships.Select(m => new TenantMembershipSummaryDto(
            m.TenantId,
            m.Tenant.Name,
            m.Tenant.Slug,
            m.Role.ToString(),
            m.IsPrimary)).ToList();

        ActiveTenantDto? activeTenantDto = null;
        if (tenantContext.HasTenant && tenantContext.TenantId.HasValue)
        {
            var activeMembership = memberships.FirstOrDefault(m => m.TenantId == tenantContext.TenantId.Value);
            if (activeMembership is not null)
            {
                activeTenantDto = new ActiveTenantDto(
                    activeMembership.Tenant.Id,
                    activeMembership.Tenant.Name,
                    activeMembership.Tenant.Slug,
                    activeMembership.Role.ToString(),
                    TenantAdminService.ToBranding(activeMembership.Tenant),
                    activeMembership.Tenant.Plan,
                    activeMembership.Tenant.EnabledModules,
                    activeMembership.Tenant.WhatsappNumber);
            }
        }

        var userDto = new UserDto(
            account.Id,
            account.Email,
            account.DisplayName,
            account.PlatformRole.ToString());

        return OperationResult<CurrentUserResponse>.Success(new CurrentUserResponse(
            userDto,
            activeTenantDto,
            availableTenants,
            account.IsPlatformAdmin));
    }

    public async Task<OperationResult<bool>> LogoutAsync(
        string rawToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return OperationResult<bool>.Success(true);
        }

        var tokenHash = jwtTokenService.ComputeTokenHash(rawToken);
        var session = await dbContext.Sessions
            .FirstOrDefaultAsync(s => s.TokenHash == tokenHash, cancellationToken);

        if (session is not null && !session.IsRevoked)
        {
            session.Revoke();
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return OperationResult<bool>.Success(true);
    }
}
