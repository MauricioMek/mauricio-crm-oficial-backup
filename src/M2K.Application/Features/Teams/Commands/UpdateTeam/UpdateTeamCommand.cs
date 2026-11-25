using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Teams.Commands.UpdateTeam;

public record UpdateTeamCommand(
    Guid Id,
    string Name,
    string? Description = null,
    Guid? LeaderId = null) : IRequest<OperationResult<bool>>;

public class UpdateTeamCommandHandler(IApplicationDbContext context)
    : IRequestHandler<UpdateTeamCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(UpdateTeamCommand request, CancellationToken cancellationToken)
    {
        var team = await context.Teams.FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);
        if (team is null)
        {
            return OperationResult<bool>.Failure(OperationError.NotFound($"Team with ID '{request.Id}' was not found."));
        }

        team.Update(request.Name, request.Description, request.LeaderId);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
