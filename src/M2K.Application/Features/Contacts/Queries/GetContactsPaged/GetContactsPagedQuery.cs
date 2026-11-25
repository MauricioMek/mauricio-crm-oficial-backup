using Foundation.Core.Models;
using M2K.Application.Common.Models;
using MediatR;

namespace M2K.Application.Features.Contacts.Queries.GetContactsPaged;

public record GetContactsPagedQuery : PagedRequest, IRequest<OperationResult<PagedResult<ContactListItemDto>>>
{
    public string? SearchTerm { get; init; }
    public Guid? OrganizationId { get; init; }
}
