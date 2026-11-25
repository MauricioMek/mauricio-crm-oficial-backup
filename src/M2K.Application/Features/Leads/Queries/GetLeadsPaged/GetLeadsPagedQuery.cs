using Foundation.Core.Models;
using M2K.Application.Common.Models;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Leads.Queries.GetLeadsPaged;

public record GetLeadsPagedQuery : PagedRequest, IRequest<OperationResult<PagedResult<LeadListItemDto>>>
{
    public string? SearchTerm { get; init; }
    public LeadStatus? Status { get; init; }
    public DateTimeOffset? CreatedFrom { get; init; }
    public DateTimeOffset? CreatedTo { get; init; }
}
