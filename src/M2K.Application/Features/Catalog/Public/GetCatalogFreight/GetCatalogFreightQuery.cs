using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Webhooks.WhatsApp;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Catalog.Public.GetCatalogFreight;

public record CatalogAddressHintDto(string Street, string District, string City, string State);

public record CatalogFreightDto(bool Available, decimal? Amount, decimal? DistanceKm, string Message, CatalogAddressHintDto? Address);

/// <summary>Delivery fee for a destination ZIP, computed by the same freight engine the WhatsApp assistant uses.</summary>
public record GetCatalogFreightQuery(Guid TenantId, string Zip) : IRequest<OperationResult<CatalogFreightDto>>;

public class GetCatalogFreightQueryHandler(
    IApplicationDbContext db,
    IDeliveryDistanceLookup distances,
    IZipAddressLookup addresses)
    : IRequestHandler<GetCatalogFreightQuery, OperationResult<CatalogFreightDto>>
{
    public async Task<OperationResult<CatalogFreightDto>> Handle(GetCatalogFreightQuery request, CancellationToken cancellationToken)
    {
        var destination = WhatsAppFreight.NormalizeZip(request.Zip);
        if (destination is null)
            return OperationResult<CatalogFreightDto>.Failure(OperationError.Validation("Informe um CEP com 8 dígitos."));

        var tenant = await db.Tenants.AsNoTracking()
            .Where(t => t.Id == request.TenantId && t.IsActive)
            .Select(t => new { t.DeliveryOriginZipCode, t.DeliveryBaseFee, t.DeliveryFranchiseKm, t.DeliveryPricePerKm })
            .FirstOrDefaultAsync(cancellationToken);
        if (tenant is null)
            return OperationResult<CatalogFreightDto>.Failure(OperationError.NotFound("Catálogo não encontrado."));

        var origin = WhatsAppFreight.NormalizeZip(tenant.DeliveryOriginZipCode);
        if (origin is null || tenant.DeliveryPricePerKm <= 0)
        {
            return OperationResult<CatalogFreightDto>.Success(
                new CatalogFreightDto(false, null, null, "Esta empresa não faz entregas por CEP. Escolha retirada.", null));
        }

        var hint = await addresses.LookupAsync(destination, cancellationToken);
        var distance = await distances.DistanceKmAsync(request.TenantId, origin, destination, cancellationToken);
        if (distance is null)
        {
            return OperationResult<CatalogFreightDto>.Success(
                new CatalogFreightDto(false, null, null, "Não consegui calcular o frete para este CEP agora. A equipe confirma pelo WhatsApp.", ToHint(hint)));
        }

        var amount = WhatsAppFreight.Amount(distance.Value, tenant.DeliveryBaseFee, tenant.DeliveryFranchiseKm, tenant.DeliveryPricePerKm);
        return OperationResult<CatalogFreightDto>.Success(
            new CatalogFreightDto(true, amount, distance.Value, WhatsAppFreight.PriceMessage(amount), ToHint(hint)));
    }

    private static CatalogAddressHintDto? ToHint(ZipAddress? a) => a is null ? null : new CatalogAddressHintDto(a.Street, a.District, a.City, a.State);
}
