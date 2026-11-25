using M2K.Domain.Common;

namespace M2K.Domain.Entities;

/// <summary>
/// One customer per tenant, anchored by the normalized WhatsApp phone.
/// The short code is the only secret a public caller needs to prefill that customer.
/// </summary>
public class CustomerPersonalLink : TenantAuditableEntity
{
    public string PhoneKey { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string? DisplayName { get; private set; }
    public string? LastZipCode { get; private set; }
    public string? LastStreet { get; private set; }
    public string? LastNumber { get; private set; }
    public string? LastDistrict { get; private set; }
    public string? LastCity { get; private set; }
    public string? LastComplement { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? ConsentAt { get; private set; }
    public string? ConsentSource { get; private set; }

    private CustomerPersonalLink() { }

    public CustomerPersonalLink(Guid tenantId, string phoneKey, string phone, string code, string? displayName, DateTime expiresAtUtc)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        PhoneKey = phoneKey;
        Phone = phone;
        Code = code;
        DisplayName = displayName;
        ExpiresAtUtc = expiresAtUtc;
    }

    public void RecordConsent(DateTime consentAtUtc, string source)
    {
        ConsentAt = consentAtUtc;
        ConsentSource = string.IsNullOrWhiteSpace(source) ? "catalog_post_checkout" : source.Trim();
    }

    public void Renew(string? displayName, DateTime expiresAtUtc)
    {
        if (!string.IsNullOrWhiteSpace(displayName)) DisplayName = displayName.Trim();
        ExpiresAtUtc = expiresAtUtc;
    }

    public void RememberAddress(string? zip, string? street, string? number, string? district, string? city, string? complement)
    {
        LastZipCode = zip;
        LastStreet = street;
        LastNumber = number;
        LastDistrict = district;
        LastCity = city;
        LastComplement = complement;
    }
}
