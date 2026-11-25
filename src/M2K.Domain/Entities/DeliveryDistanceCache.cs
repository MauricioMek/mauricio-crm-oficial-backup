using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class DeliveryDistanceCache : TenantAuditableEntity
{
    public string OriginZipCode { get; private set; } = string.Empty;
    public string DestinationZipCode { get; private set; } = string.Empty;
    public decimal DistanceKm { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }

    private DeliveryDistanceCache() { }

    public DeliveryDistanceCache(Guid tenantId, string originZipCode, string destinationZipCode, decimal distanceKm, DateTime expiresAtUtc)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        OriginZipCode = originZipCode;
        DestinationZipCode = destinationZipCode;
        DistanceKm = distanceKm;
        ExpiresAtUtc = expiresAtUtc;
    }

    public void Refresh(decimal distanceKm, DateTime expiresAtUtc)
    {
        DistanceKm = distanceKm;
        ExpiresAtUtc = expiresAtUtc;
    }
}
