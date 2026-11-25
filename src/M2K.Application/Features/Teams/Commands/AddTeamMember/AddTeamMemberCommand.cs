using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Teams.Commands.AddTeamMember;

public record AddTeamMemberCommand(Guid TeamId, Guid AccountId) : IRequest<OperationResult<bool>>;

public class AddTeamMemberCommandHandler(IApplicationDbContext context)
    : IRequestHandler<AddTeamMemberCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(AddTeamMemberCommand request, CancellationToken cancellationToken)
    {
        var teamExists = await context.Teams.AnyAsync(t => t.Id == request.TeamId, cancellationToken);
        if (!teamExists)
        {
            return OperationResult<bool>.Failure(OperationError.NotFound($"Team with ID '{request.TeamId}' was not found."));
        }

        var memberExists = await context.Memberships.AnyAsync(m => m.AccountId == request.AccountId && m.IsActive, cancellationToken);
        if (!memberExists)
        {
            return OperationResult<bool>.Failure(OperationError.NotFound($"Collaborator with ID '{request.AccountId}' was not found in this tenant."));
        }

        var alreadyInTeam = await context.TeamMembers
            .AnyAsync(tm => tm.TeamId == request.TeamId && tm.AccountId == request.AccountId, cancellationToken);

        if (alreadyInTeam)
        {
            return OperationResult<bool>.Success(true);
        }

        var tm = new TeamMember(request.TeamId, request.AccountId);
        context.TeamMembers.Add(tm);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
