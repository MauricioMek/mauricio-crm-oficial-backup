using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Opportunities.Queries.GetOpportunityById;

public record GetOpportunityByIdQuery(Guid Id) : IRequest<OperationResult<OpportunityDetailDto>>;
