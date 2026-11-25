using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace M2K.Infrastructure.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute(string permission) : AuthorizeAttribute(policy: PolicyPrefix + permission)
{
    public const string PolicyPrefix = "perm:";
    public string Permission { get; } = permission;
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequirePlanModuleAttribute(PlanModule module) : AuthorizeAttribute(policy: PolicyPrefix + (int)module)
{
    public const string PolicyPrefix = "plan:";
    public PlanModule Module { get; } = module;
}

public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}

public sealed class PlanModuleRequirement(PlanModule module) : IAuthorizationRequirement
{
    public PlanModule Module { get; } = module;
}

public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(RequirePermissionAttribute.PolicyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var permission = policyName[RequirePermissionAttribute.PolicyPrefix.Length..];
            return new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(permission))
                .Build();
        }

        if (policyName.StartsWith(RequirePlanModuleAttribute.PolicyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var rawModule = policyName[RequirePlanModuleAttribute.PolicyPrefix.Length..];
            if (int.TryParse(rawModule, out var moduleVal))
            {
                return new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddRequirements(new PlanModuleRequirement((PlanModule)moduleVal))
                    .Build();
            }
        }

        return await base.GetPolicyAsync(policyName);
    }
}

public sealed class PermissionAuthorizationHandler(ITenantContext tenantContext) : IAuthorizationHandler
{
    public Task HandleAsync(AuthorizationHandlerContext context)
    {
        foreach (var req in context.Requirements)
        {
            if (req is PermissionRequirement permReq)
            {
                if (tenantContext.IsPlatformAdmin || tenantContext.Permissions.Allows(permReq.Permission))
                {
                    context.Succeed(permReq);
                }
            }
            else if (req is PlanModuleRequirement planReq)
            {
                if (tenantContext.IsPlatformAdmin || tenantContext.HasModuleAccess(planReq.Module))
                {
                    context.Succeed(planReq);
                }
            }
        }

        return Task.CompletedTask;
    }
}
