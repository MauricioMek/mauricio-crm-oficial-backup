using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Contacts.Queries.GetContactById;

public record GetContactByIdQuery(Guid Id) : IRequest<OperationResult<ContactDetailDto>>;
