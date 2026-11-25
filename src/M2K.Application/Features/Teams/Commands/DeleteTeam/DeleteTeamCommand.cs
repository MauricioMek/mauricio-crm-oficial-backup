using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Teams.Commands.DeleteTeam;

public record DeleteTeamCommand(Guid Id) : IRequest<OperationResult<bool>>;

public class DeleteTeamCommandHandler(IApplicationDbContext context)
    : IRequestHandler<DeleteTeamCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(DeleteTeamCommand request, CancellationToken cancellationToken)
    {
        var team = await context.Teams.FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);
        if (team is null)
        {
            return OperationResult<bool>.Failure(OperationError.NotFound($"Team with ID '{request.Id}' was not found."));
        }

        var members = await context.TeamMembers
            .Where(m => m.TeamId == request.Id)
            .ToListAsync(cancellationToken);

        if (members.Count > 0)
        {
            context.TeamMembers.RemoveRange(members);
        }

        context.Teams.Remove(team);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
