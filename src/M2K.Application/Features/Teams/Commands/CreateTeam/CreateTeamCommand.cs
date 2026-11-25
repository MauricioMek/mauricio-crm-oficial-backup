using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Teams.Commands.CreateTeam;

public record CreateTeamCommand(
    string Name,
    string? Description = null,
    Guid? LeaderId = null) : IRequest<OperationResult<Guid>>;

public class CreateTeamCommandHandler(IApplicationDbContext context)
    : IRequestHandler<CreateTeamCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateTeamCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var exists = await context.Teams
            .AnyAsync(t => t.Name.ToLower() == name.ToLower(), cancellationToken);

        if (exists)
        {
            return OperationResult<Guid>.Failure(OperationError.Conflict($"A team with name '{name}' already exists."));
        }

        var team = new Team(name, request.Description, request.LeaderId);
        context.Teams.Add(team);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<Guid>.Success(team.Id);
    }
}
