using System.Security.Claims;
using Foundation.Access.Authorization;
using Foundation.Access.Tenancy;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace M2K.Infrastructure.Multitenancy;

public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public const string TenantHeaderName = "X-Tenant-Id";
    public const string TenantClaimType = "tenant_id";

    public async Task InvokeAsync(
        HttpContext context,
        IApplicationDbContext dbContext,
        ITenantContext tenantContext,
        IJwtTokenService jwtTokenService)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var userIdString = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? context.User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(userIdString, out var userId))
        {
            await next(context);
            return;
        }

        // 1. Session Revocation Check
        if (context.Request.Headers.Authorization.FirstOrDefault() is { } authHeader 
            && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var rawToken = authHeader["Bearer ".Length..].Trim();
            if (!string.IsNullOrEmpty(rawToken))
            {
                var tokenHash = jwtTokenService.ComputeTokenHash(rawToken);
                var isRevoked = await dbContext.Sessions
                    .AsNoTracking()
                    .AnyAsync(s => s.TokenHash == tokenHash && s.RevokedAtUtc != null);

                if (isRevoked)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new
                    {
                        statusCode = 401,
                        error = "SESSION_REVOKED",
                        message = "A sessão foi revogada. Faça login novamente."
                    });
                    return;
                }
            }
        }

        // 2. Candidate Tenant Resolution
        Guid? candidateTenantId = null;
        var headerValue = context.Request.Headers[TenantHeaderName].FirstOrDefault();
        if (Guid.TryParse(headerValue, out var fromHeader))
        {
            candidateTenantId = fromHeader;
        }
        else
        {
            var claimValue = context.User.FindFirst(TenantClaimType)?.Value;
            if (Guid.TryParse(claimValue, out var fromClaim))
            {
                candidateTenantId = fromClaim;
            }
        }

        if (candidateTenantId.HasValue)
        {
            var targetTenantId = candidateTenantId.Value;
            var isPlatformAdmin = context.User.HasClaim("platform_admin", "true");

            if (isPlatformAdmin)
            {
                var tenant = await dbContext.Tenants
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Id == targetTenantId && t.IsActive);

                if (tenant != null)
                {
                    tenantContext.SetTenant(
                        tenant.Id,
                        TenantAccessRole.Owner,
                        new PermissionSet(["*"], []),
                        isPlatformAdmin: true,
                        plan: tenant.Plan,
                        enabledModules: tenant.EnabledModules);
                }
            }
            else
            {
                // Verify user actually belongs to this tenant
                var membership = await dbContext.Memberships
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Include(m => m.Tenant)
                    .FirstOrDefaultAsync(m => m.AccountId == userId 
                                           && m.TenantId == targetTenantId 
                                           && m.IsActive 
                                           && m.Tenant.IsActive);

                if (membership is null)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new
                    {
                        statusCode = 403,
                        error = "FORBIDDEN",
                        message = "O usuário autenticado não possui acesso ao Tenant especificado."
                    });
                    return;
                }

                var permissions = RolePermissionMapper.GetEffectivePermissions(
                    membership.Role,
                    membership.CustomGrants,
                    membership.CustomDenials);

                tenantContext.SetTenant(
                    membership.TenantId,
                    membership.Role,
                    permissions,
                    isPlatformAdmin: false,
                    plan: membership.Tenant.Plan,
                    enabledModules: membership.Tenant.EnabledModules);
            }
        }

        await next(context);
    }
}
