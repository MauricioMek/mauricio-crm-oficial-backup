using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Leads.Queries.GetLeadById;

public record GetLeadByIdQuery(Guid Id) : IRequest<OperationResult<LeadDetailDto>>;
