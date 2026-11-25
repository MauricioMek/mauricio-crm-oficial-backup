using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Organizations.Queries.GetOrganizationById;

public record GetOrganizationByIdQuery(Guid Id) : IRequest<OperationResult<OrganizationDetailDto>>;
