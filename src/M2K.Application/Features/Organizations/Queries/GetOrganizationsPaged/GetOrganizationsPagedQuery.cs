using Foundation.Core.Models;
using M2K.Application.Common.Models;
using MediatR;

namespace M2K.Application.Features.Organizations.Queries.GetOrganizationsPaged;

public record GetOrganizationsPagedQuery : PagedRequest, IRequest<OperationResult<PagedResult<OrganizationListItemDto>>>
{
    public string? SearchTerm { get; init; }
}
