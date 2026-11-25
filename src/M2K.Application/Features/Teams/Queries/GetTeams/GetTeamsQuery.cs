using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Teams.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Teams.Queries.GetTeams;

public record GetTeamsQuery : IRequest<OperationResult<List<TeamDto>>>;

public class GetTeamsQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetTeamsQuery, OperationResult<List<TeamDto>>>
{
    public async Task<OperationResult<List<TeamDto>>> Handle(GetTeamsQuery request, CancellationToken cancellationToken)
    {
        var teams = await context.Teams
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);

        var teamIds = teams.Select(t => t.Id).ToList();
        var leaderIds = teams.Where(t => t.LeaderId.HasValue).Select(t => t.LeaderId!.Value).Distinct().ToList();

        var leaders = await context.Accounts
            .AsNoTracking()
            .Where(a => leaderIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);

        var counts = await context.TeamMembers
            .AsNoTracking()
            .Where(tm => teamIds.Contains(tm.TeamId))
            .GroupBy(tm => tm.TeamId)
            .Select(g => new { TeamId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TeamId, x => x.Count, cancellationToken);

        var dtoList = teams.Select(t => new TeamDto(
            t.Id,
            t.Name,
            t.Description,
            t.LeaderId,
            t.LeaderId.HasValue && leaders.TryGetValue(t.LeaderId.Value, out var lName) ? lName : null,
            counts.TryGetValue(t.Id, out var count) ? count : 0,
            t.IsActive,
            t.CreatedAtUtc)).ToList();

        return OperationResult<List<TeamDto>>.Success(dtoList);
    }
}
