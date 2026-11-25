using Foundation.Access.Tenancy;
using M2K.Domain.Entities;
using TenantMembership = M2K.Domain.Entities.TenantMembership;

namespace M2K.UnitTests.Common.TestBuilders;

public class TenantMembershipBuilder
{
    private Guid _id = Guid.NewGuid();
    private Guid _tenantId = Guid.NewGuid();
    private Guid _accountId = Guid.NewGuid();
    private TenantAccessRole _role = TenantAccessRole.Member;
    private bool _isPrimary = false;
    private readonly List<string> _customGrants = [];
    private readonly List<string> _customDenials = [];

    public TenantMembershipBuilder ForTenant(Guid tenantId)
    {
        _tenantId = tenantId;
        return this;
    }

    public TenantMembershipBuilder ForAccount(Guid accountId)
    {
        _accountId = accountId;
        return this;
    }

    public TenantMembershipBuilder WithRole(TenantAccessRole role)
    {
        _role = role;
        return this;
    }

    public TenantMembershipBuilder AsPrimary()
    {
        _isPrimary = true;
        return this;
    }

    public TenantMembershipBuilder WithGrant(string grant)
    {
        _customGrants.Add(grant);
        return this;
    }

    public TenantMembershipBuilder WithDenial(string denial)
    {
        _customDenials.Add(denial);
        return this;
    }

    public TenantMembership Build()
    {
        return new TenantMembership(_id)
        {
            TenantId = _tenantId,
            AccountId = _accountId,
            Role = _role,
            IsPrimary = _isPrimary,
            CustomGrants = _customGrants,
            CustomDenials = _customDenials
        };
    }
}
