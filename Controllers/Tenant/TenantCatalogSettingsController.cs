using Foundation.Access.Tenancy;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Tenant;

/// <summary>Self-service look of the public catalog, editable by the tenant's own owner/admin (not only the SuperAdmin).</summary>
[ApiController]
[Authorize]
public sealed class TenantCatalogSettingsController(ITenantAdminService tenantAdminService, ITenantContext tenantContext) : ControllerBase
{
    public sealed record UpdateCatalogAppearanceRequest(string? CatalogPrimaryColorHex, string? CatalogThemeMode, string? WhatsappNumber = null);

    [HttpPut("api/tenant/catalog-appearance")]
    public async Task<IActionResult> Update([FromBody] UpdateCatalogAppearanceRequest request, CancellationToken ct)
    {
        if (!tenantContext.HasTenant || tenantContext.TenantId is not { } tenantId)
            return NotFound(new { error = "not_found", message = "Nenhum tenant ativo." });

        if (tenantContext.Role is not (TenantAccessRole.Owner or TenantAccessRole.Admin))
            return StatusCode(StatusCodes.Status403Forbidden, new { error = "forbidden", message = "Apenas proprietários e administradores alteram a aparência do catálogo." });

        var result = await tenantAdminService.UpdateCatalogAppearanceAsync(
            tenantId, request.CatalogPrimaryColorHex, request.CatalogThemeMode, request.WhatsappNumber, ct);
        if (result.IsSuccess) return Ok(result.Value);

        var error = result.Error!;
        var status = error.Code.ToLowerInvariant() == "not_found" ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
        return StatusCode(status, new { error = error.Code, message = error.Message });
    }
}
