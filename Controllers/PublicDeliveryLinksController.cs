using M2K.Application.Features.Catalog.PersonalLinks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace M2K_n8n_Saas.Controllers;

[ApiController]
[Route("api/public/delivery-links")]
[AllowAnonymous]
[EnableCors("public-forms")]
[EnableRateLimiting("public-forms")]
public sealed class PublicDeliveryLinksController(ISender mediator) : ControllerBase
{
    [HttpGet("{code}")]
    public async Task<IActionResult> Resolve(string code, [FromQuery] string? slug, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ResolvePersonalDeliveryLinkQuery(code, slug), cancellationToken);
        if (result.IsFailure)
            return NotFound(new { error = "not_found", message = "Link não encontrado." });

        var link = result.Value!;
        return Ok(new
        {
            displayName = link.DisplayName,
            phoneMasked = link.PhoneMasked,
            catalogUrl = link.CatalogUrl,
            phone = link.Phone,
            lastAddress = new
            {
                zipCode = link.LastAddress.ZipCode,
                street = link.LastAddress.Street,
                number = link.LastAddress.Number,
                district = link.LastAddress.District,
                city = link.LastAddress.City,
                complement = link.LastAddress.Complement
            }
        });
    }
}
