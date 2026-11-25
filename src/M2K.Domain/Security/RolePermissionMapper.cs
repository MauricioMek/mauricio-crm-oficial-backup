using Foundation.Access.Authorization;
using Foundation.Access.Tenancy;

namespace M2K.Domain.Security;

/// <summary>
/// Maps high-level tenant roles and granular overrides to Foundation's PermissionSet.
/// Provides default grants for Owner, Admin, Billing, and Member.
/// </summary>
public static class RolePermissionMapper
{
    public static PermissionSet GetEffectivePermissions(
        TenantAccessRole role,
        IEnumerable<string>? customGrants = null,
        IEnumerable<string>? customDenials = null)
    {
        var grants = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var denials = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Standard role baselines
        switch (role)
        {
            case TenantAccessRole.Owner:
                grants.Add("*");
                break;

            case TenantAccessRole.Admin:
                grants.Add(CrmPermissions.All);
                grants.Add("automation.*");
                grants.Add("integration.*");
                grants.Add("tenant.members.*");
                grants.Add("tenant.settings.*");
                break;

            case TenantAccessRole.Billing:
                grants.Add("tenant.billing.*");
                grants.Add("tenant.subscription.*");
                grants.Add("tenant.settings.read");
                break;

            case TenantAccessRole.Member:
            default:
                grants.Add(CrmPermissions.Leads.Read);
                grants.Add(CrmPermissions.Leads.Create);
                grants.Add(CrmPermissions.Leads.Update);
                grants.Add(CrmPermissions.Contacts.Read);
                grants.Add(CrmPermissions.Pipeline.Read);
                grants.Add(CrmPermissions.Activities.Read);
                grants.Add(CrmPermissions.Activities.Create);
                grants.Add("automation.read");
                break;
        }

        // Apply custom grants
        if (customGrants != null)
        {
            foreach (var grant in customGrants)
            {
                if (!string.IsNullOrWhiteSpace(grant))
                {
                    grants.Add(grant.Trim());
                }
            }
        }

        // Apply custom denials (denials take precedence in PermissionSet)
        if (customDenials != null)
        {
            foreach (var denial in customDenials)
            {
                if (!string.IsNullOrWhiteSpace(denial))
                {
                    denials.Add(denial.Trim());
                }
            }
        }

        return new PermissionSet(grants, denials);
    }
}
