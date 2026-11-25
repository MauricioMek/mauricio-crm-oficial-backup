using Foundation.Core.Utilities;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class Contact : TenantAuditableEntity
{
    public string Name { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public Guid? OrganizationId { get; private set; }

    #pragma warning disable CS8618
    private Contact() { } // EF Core
    #pragma warning restore CS8618

    public Contact(string name, string? email, string? phone, Guid? organizationId = null) : base(Guid.NewGuid())
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        Email = email?.Trim();
        Phone = phone?.Trim();
        OrganizationId = organizationId;
    }

    public void UpdateInfo(string? email, string? phone)
    {
        Email = email?.Trim();
        Phone = phone?.Trim();
    }

    public void UpdateName(string name)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
    }

    public void UpdateDetails(string name, string? email, string? phone)
    {
        UpdateName(name);
        UpdateInfo(email, phone);
    }

    public void AssignToOrganization(Guid? organizationId)
    {
        OrganizationId = organizationId;
    }
}
