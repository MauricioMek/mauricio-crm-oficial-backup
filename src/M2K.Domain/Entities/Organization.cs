using Foundation.Core.Utilities;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class Organization : TenantAuditableEntity
{
    public string Name { get; private set; }
    public string? Industry { get; private set; }
    public string? Website { get; private set; }

    #pragma warning disable CS8618
    private Organization() { } // EF Core
    #pragma warning restore CS8618

    public Organization(string name, string? industry, string? website) : base(Guid.NewGuid())
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        Industry = industry?.Trim();
        Website = website?.Trim();
    }

    public void UpdateInfo(string name, string? industry, string? website)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        Industry = industry?.Trim();
        Website = website?.Trim();
    }
}
