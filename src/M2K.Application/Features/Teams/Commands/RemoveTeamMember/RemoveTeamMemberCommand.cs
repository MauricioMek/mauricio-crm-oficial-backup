using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Teams.Commands.RemoveTeamMember;

public record RemoveTeamMemberCommand(Guid TeamId, Guid AccountId) : IRequest<OperationResult<bool>>;

public class RemoveTeamMemberCommandHandler(IApplicationDbContext context)
    : IRequestHandler<RemoveTeamMemberCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(RemoveTeamMemberCommand request, CancellationToken cancellationToken)
    {
        var record = await context.TeamMembers
            .FirstOrDefaultAsync(tm => tm.TeamId == request.TeamId && tm.AccountId == request.AccountId, cancellationToken);

        if (record is null)
        {
            return OperationResult<bool>.Failure(OperationError.NotFound("Member is not assigned to this team."));
        }

        context.TeamMembers.Remove(record);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
