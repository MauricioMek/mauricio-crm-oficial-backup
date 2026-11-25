using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Admin;

/// <summary>SuperAdmin-only tenant provisioning and white-label branding.</summary>
[ApiController]
[Authorize(Policy = "PlatformAdmin")]
public sealed class AdminTenantController(ITenantAdminService tenantAdminService) : ControllerBase
{
    [HttpGet("api/admin/metrics")]
    public async Task<IActionResult> Metrics(CancellationToken ct)
    {
        var result = await tenantAdminService.GetPlatformMetricsAsync(ct);
        return result.IsFailure ? ToError(result.Error!) : Ok(result.Value);
    }

    [HttpPost("api/admin/tenants")]
    public async Task<IActionResult> Create([FromBody] CreateTenantRequest request, CancellationToken ct)
    {
        var result = await tenantAdminService.CreateTenantAsync(request, ct);
        return result.IsFailure ? ToError(result.Error!) : StatusCode(StatusCodes.Status201Created, result.Value);
    }

    [HttpGet("api/admin/tenants")]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var result = await tenantAdminService.ListTenantsAsync(ct);
        return result.IsFailure ? ToError(result.Error!) : Ok(result.Value);
    }

    [HttpGet("api/admin/tenants/{tenantId:guid}/branding")]
    public async Task<IActionResult> GetBranding(Guid tenantId, CancellationToken ct)
    {
        var result = await tenantAdminService.GetBrandingAsync(tenantId, ct);
        return result.IsFailure ? ToError(result.Error!) : Ok(result.Value);
    }

    [HttpPut("api/admin/tenants/{tenantId:guid}/branding")]
    public async Task<IActionResult> UpdateBranding(
        Guid tenantId,
        [FromBody] UpdateTenantBrandingRequest request,
        CancellationToken ct)
    {
        var result = await tenantAdminService.UpdateBrandingAsync(tenantId, request, ct);
        return result.IsFailure ? ToError(result.Error!) : Ok(result.Value);
    }

    [HttpPut("api/admin/tenants/{tenantId:guid}/plan")]
    public async Task<IActionResult> UpdatePlan(
        Guid tenantId,
        [FromBody] UpdateTenantPlanRequest request,
        CancellationToken ct)
    {
        var result = await tenantAdminService.UpdatePlanAsync(tenantId, request, ct);
        return result.IsFailure ? ToError(result.Error!) : Ok(result.Value);
    }

    /// <summary>Branding of the caller's active tenant, used by the frontend to theme itself.</summary>
    [HttpGet("api/tenant/branding")]
    [Authorize]
    public async Task<IActionResult> GetCurrentBranding(
        [FromServices] ITenantContext tenantContext,
        CancellationToken ct)
    {
        if (!tenantContext.HasTenant || tenantContext.TenantId is not { } tenantId)
            return NotFound(new { error = "not_found", message = "Nenhum tenant ativo." });

        var result = await tenantAdminService.GetBrandingAsync(tenantId, ct);
        return result.IsFailure ? ToError(result.Error!) : Ok(result.Value);
    }

    private ObjectResult ToError(OperationError error)
    {
        var status = error.Code.ToLowerInvariant() switch
        {
            "conflict" or "already_exists" => StatusCodes.Status409Conflict,
            "not_found" => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status400BadRequest
        };

        return StatusCode(status, new { error = error.Code, message = error.Message });
    }
}
