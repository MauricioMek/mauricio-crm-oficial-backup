using M2K.Application.Features.Attendance;
using M2K.Application.Features.Catalog.Public.GetCatalogFreight;
using M2K.Application.Features.Products;
using M2K.Application.Features.Catalog.Public.GetPublicCatalog;
using M2K.Application.Features.Catalog.Public.SubmitCatalogOrder;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace M2K_n8n_Saas.Controllers;

[ApiController]
[Route("api/public/catalog")]
[AllowAnonymous]
[EnableCors("public-forms")]
[EnableRateLimiting("public-forms")]
public sealed class PublicCatalogController(ISender mediator) : ControllerBase
{
    [HttpGet("{identifier}")]
    public async Task<IActionResult> GetCatalog(string identifier, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetPublicCatalogQuery(identifier), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        var catalog = result.Value!;
        return Ok(new
        {
            tenantId = catalog.TenantId,
            name = catalog.Name,
            slug = catalog.Slug,
            primaryColorHex = catalog.PrimaryColorHex,
            secondaryColorHex = catalog.SecondaryColorHex,
            logoUrl = catalog.LogoUrl,
            whatsappNumber = catalog.WhatsappNumber,
            themeMode = catalog.ThemeMode,
            fulfillment = catalog.Fulfillment is null ? null : new
            {
                deliveryAvailable = catalog.Fulfillment.DeliveryAvailable,
                pickupAddress = catalog.Fulfillment.PickupAddress,
                pickupMinutes = catalog.Fulfillment.PickupMinutes,
                deliveryMinutes = catalog.Fulfillment.DeliveryMinutes,
                isOpenNow = catalog.Fulfillment.IsOpenNow
            },
            products = catalog.Products.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                description = p.Description,
                category = p.Category,
                unitPrice = p.UnitPrice,
                currency = p.Currency,
                imageUrl = p.ImageUrl,
                accentLabel = p.AccentLabel,
                estimatedDurationMinutes = p.EstimatedDurationMinutes,
                type = (int)p.Type,
                preparationNotes = p.PreparationNotes,
                serviceModalities = ServiceModalityMap.ToNames(p.ServiceModalities)
            }),
            categories = (catalog.Categories ?? []).Select(c => new
            {
                id = c.Id,
                name = c.Name,
                imageUrl = c.ImageUrl,
                displayOrder = c.DisplayOrder
            })
        });
    }

    /// <summary>Delivery fee (and an address hint) for a destination ZIP, read live from the company's freight rule.</summary>
    [HttpPost("freight")]
    public async Task<IActionResult> Freight(
        [FromBody] GetCatalogFreightQuery request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(request, cancellationToken);
        if (result.IsFailure)
        {
            var body = new { error = result.Error?.Code, message = result.Error?.Message };
            return result.Error?.Code == "not_found" ? NotFound(body) : BadRequest(body);
        }

        var quote = result.Value!;
        return Ok(new
        {
            available = quote.Available,
            amount = quote.Amount,
            distanceKm = quote.DistanceKm,
            message = quote.Message,
            address = quote.Address
        });
    }

    [HttpPost("order")]
    public async Task<IActionResult> SubmitOrder(
        [FromBody] SubmitCatalogOrderCommand request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(request, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(new
        {
            success = true,
            leadId = result.Value!.LeadId,
            opportunityId = result.Value.OpportunityId,
            calendarEventId = result.Value.CalendarEventId,
            fulfillment = result.Value.Fulfillment,
            freightAmount = result.Value.FreightAmount,
            total = result.Value.Total,
            paymentMethod = result.Value.PaymentMethod,
            changeFor = result.Value.ChangeFor,
            statusUrl = $"/status/{result.Value.OpportunityId}",
            message = "Pedido registrado no catálogo."
        });
    }

    [HttpPost("{slug}/consent-personal-link")]
    public async Task<IActionResult> ConsentPersonalLink(string slug, [FromBody] ConsentBody body, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GrantPersonalLinkConsentCommand(slug, body.OrderId, body.Consent), cancellationToken);
        if (result.IsFailure)
        {
            var error = new { error = result.Error?.Code, message = result.Error?.Message };
            return result.Error?.Code == "not_found" ? NotFound(error) : BadRequest(error);
        }

        return Ok(new { code = result.Value!.Code, shortPath = result.Value.ShortPath });
    }

    public sealed record ConsentBody(Guid OrderId, bool Consent);
}
