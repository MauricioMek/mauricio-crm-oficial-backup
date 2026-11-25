using Foundation.Core.Utilities;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class Team : TenantAuditableEntity
{
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public Guid? LeaderId { get; private set; }
    public bool IsActive { get; private set; }

    #pragma warning disable CS8618
    private Team() { }
    #pragma warning restore CS8618

    public Team(string name, string? description = null, Guid? leaderId = null) : base(Guid.NewGuid())
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name)).Trim();
        Description = description?.Trim();
        LeaderId = leaderId;
        IsActive = true;
    }

    public void Update(string name, string? description, Guid? leaderId)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name)).Trim();
        Description = description?.Trim();
        LeaderId = leaderId;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
