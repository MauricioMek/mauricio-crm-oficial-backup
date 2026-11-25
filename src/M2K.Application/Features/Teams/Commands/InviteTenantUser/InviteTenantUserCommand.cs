using Foundation.Access.Abstractions;
using Foundation.Access.Accounts;
using Foundation.Access.Tenancy;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Account = M2K.Domain.Entities.Account;
using TenantMembership = M2K.Domain.Entities.TenantMembership;

namespace M2K.Application.Features.Teams.Commands.InviteTenantUser;

public record InviteTenantUserCommand(
    string Email,
    string DisplayName,
    TenantAccessRole Role,
    Guid? TeamId = null) : IRequest<OperationResult<Guid>>;

public class InviteTenantUserCommandHandler(
    IApplicationDbContext context,
    ITenantContext tenantContext,
    IPasswordHasher passwordHasher) : IRequestHandler<InviteTenantUserCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(InviteTenantUserCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is null)
        {
            return OperationResult<Guid>.Failure(OperationError.Unauthorized("A valid tenant context is required."));
        }

        var tenantId = tenantContext.TenantId.Value;
        var email = request.Email.Trim().ToLowerInvariant();

        // Check if account exists
        var account = await context.Accounts
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.Email.ToLower() == email, cancellationToken);

        if (account is null)
        {
            var initialCreds = passwordHasher.HashPassword("M2K_Temp_" + Guid.NewGuid().ToString("N")[..8] + "!");
            account = new Account(Guid.NewGuid())
            {
                Email = email,
                DisplayName = request.DisplayName.Trim(),
                Status = AccountStatus.Active,
                PlatformRole = PlatformAccessRole.None,
                PasswordHash = initialCreds.HashBase64,
                PasswordSalt = initialCreds.SaltBase64,
                PasswordIterations = initialCreds.Iterations,
                ActivatedAtUtc = DateTime.UtcNow
            };
            context.Accounts.Add(account);
        }

        // Check if already a member of this tenant
        var existingMembership = await context.Memberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.AccountId == account.Id, cancellationToken);

        if (existingMembership != null)
        {
            return OperationResult<Guid>.Failure(OperationError.Conflict($"User '{email}' is already a collaborator in this tenant."));
        }

        var membership = new TenantMembership(Guid.NewGuid())
        {
            AccountId = account.Id,
            Account = account,
            TenantId = tenantId,
            Role = request.Role,
            IsPrimary = false,
            IsActive = true
        };
        context.Memberships.Add(membership);

        if (request.TeamId.HasValue && request.TeamId.Value != Guid.Empty)
        {
            var teamExists = await context.Teams.AnyAsync(t => t.Id == request.TeamId.Value, cancellationToken);
            if (teamExists)
            {
                context.TeamMembers.Add(new TeamMember(request.TeamId.Value, account.Id));
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        return OperationResult<Guid>.Success(membership.Id);
    }
}
