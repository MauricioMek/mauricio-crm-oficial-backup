using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Teams.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Teams.Queries.GetCollaborators;

public record GetCollaboratorsQuery : IRequest<OperationResult<List<CollaboratorDto>>>;

public class GetCollaboratorsQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetCollaboratorsQuery, OperationResult<List<CollaboratorDto>>>
{
    public async Task<OperationResult<List<CollaboratorDto>>> Handle(GetCollaboratorsQuery request, CancellationToken cancellationToken)
    {
        var memberships = await context.Memberships
            .AsNoTracking()
            .Include(m => m.Account)
            .OrderBy(m => m.Account.DisplayName)
            .ToListAsync(cancellationToken);

        var accountIds = memberships.Select(m => m.AccountId).ToList();

        var teamMemberships = await context.TeamMembers
            .AsNoTracking()
            .Include(tm => tm.Team)
            .Where(tm => accountIds.Contains(tm.AccountId) && tm.Team != null)
            .ToListAsync(cancellationToken);

        var teamsByAccount = teamMemberships
            .GroupBy(tm => tm.AccountId)
            .ToDictionary(g => g.Key, g => g.Select(tm => tm.Team!.Name).ToList());

        var result = memberships.Select(m => new CollaboratorDto(
            m.AccountId,
            m.Account.DisplayName,
            m.Account.Email,
            m.Role.ToString(),
            m.IsActive,
            teamsByAccount.TryGetValue(m.AccountId, out var tList) ? tList : [],
            m.CreatedAtUtc)).ToList();

        return OperationResult<List<CollaboratorDto>>.Success(result);
    }
}
