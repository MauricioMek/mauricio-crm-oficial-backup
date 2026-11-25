using M2K.Application.Features.Cash;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

/// <summary>Daily operational cash register (Caixa Diário) for counter sales, receipts and adjustments.</summary>
[ApiController]
[Route("api/crm/cash")]
[Authorize]
public sealed class CashController(ISender mediator) : ControllerBase
{
    [HttpGet("daily")]
    [RequirePermission(CrmPermissions.Opportunities.Read)]
    public async Task<IActionResult> GetDaily([FromQuery] string? date, CancellationToken cancellationToken)
    {
        DateOnly? parsedDate = null;
        if (!string.IsNullOrWhiteSpace(date) && DateOnly.TryParse(date, out var d))
        {
            parsedDate = d;
        }

        var result = await mediator.Send(new GetDailyCashQuery(parsedDate), cancellationToken);
        return Ok(result.Value);
    }

    [HttpPost("orders/{id:guid}/pay")]
    [RequirePermission(CrmPermissions.Opportunities.Update)]
    public async Task<IActionResult> PayOrder(Guid id, [FromBody] PayOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new PayCashOrderCommand(id, request.PaymentMethod, request.PaidAmount), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error!.Code == "not_found"
                ? NotFound(new { error = result.Error.Code, message = result.Error.Message })
                : BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPut("orders/{id:guid}/payment-method")]
    [RequirePermission(CrmPermissions.Opportunities.Update)]
    public async Task<IActionResult> ChangePaymentMethod(Guid id, [FromBody] ChangePaymentMethodRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ChangeCashOrderPaymentMethodCommand(id, request.PaymentMethod), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error!.Code == "not_found"
                ? NotFound(new { error = result.Error.Code, message = result.Error.Message })
                : BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPut("orders/{id:guid}/adjust")]
    [RequirePermission(CrmPermissions.Opportunities.Update)]
    public async Task<IActionResult> AdjustValue(Guid id, [FromBody] AdjustValueRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new AdjustCashOrderValueCommand(id, request.NewTotal, request.Reason), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error!.Code == "not_found"
                ? NotFound(new { error = result.Error.Code, message = result.Error.Message })
                : BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost("mark-all-paid")]
    [RequirePermission(CrmPermissions.Opportunities.Update)]
    public async Task<IActionResult> MarkAllPaid([FromBody] MarkAllPaidRequest? request, CancellationToken cancellationToken)
    {
        DateOnly? parsedDate = null;
        if (!string.IsNullOrWhiteSpace(request?.Date) && DateOnly.TryParse(request.Date, out var d))
        {
            parsedDate = d;
        }

        var result = await mediator.Send(new MarkAllCashOrdersPaidCommand(parsedDate, request?.DefaultPaymentMethod), cancellationToken);
        return Ok(result.Value);
    }

    public sealed record PayOrderRequest(string PaymentMethod, decimal? PaidAmount);
    public sealed record ChangePaymentMethodRequest(string PaymentMethod);
    public sealed record AdjustValueRequest(decimal NewTotal, string Reason);
    public sealed record MarkAllPaidRequest(string? Date, string? DefaultPaymentMethod);
}
