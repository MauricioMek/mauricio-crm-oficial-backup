using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Opportunities.Commands.UpdateOpportunity;

public record UpdateOpportunityCommand(
    Guid OpportunityId,
    string Name,
    decimal Amount,
    string Currency,
    Guid? ContactId,
    Guid? OrganizationId) : IRequest<OperationResult<Unit>>;
