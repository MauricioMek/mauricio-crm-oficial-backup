using M2K.Application.Features.Customers;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

/// <summary>Customers of the tenant, one per WhatsApp number, with their order history.</summary>
[ApiController]
[Route("api/crm/customers")]
[Authorize]
public sealed class CustomersController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [RequirePermission(CrmPermissions.Leads.Read)]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] string? filter,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCustomersQuery(search, filter), cancellationToken);
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}/history")]
    [RequirePermission(CrmPermissions.Leads.Read)]
    public async Task<IActionResult> History(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCustomerHistoryQuery(id), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPut("{id:guid}/preferences")]
    [RequirePermission(CrmPermissions.Leads.Update)]
    public async Task<IActionResult> SetPreferences(
        Guid id,
        [FromBody] SetPreferencesBody body,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new SetCustomerPreferencesCommand(id, body.Notes), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error!.Code == "not_found"
                ? NotFound(new { error = result.Error.Code, message = result.Error.Message })
                : BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { message = "Anotações salvas." });
    }

    public sealed record SetPreferencesBody(string? Notes);
}
