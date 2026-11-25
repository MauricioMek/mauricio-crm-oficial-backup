using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Contacts.Commands.CreateContact;

public record CreateContactCommand(
    string Name,
    string? Email,
    string? Phone,
    Guid? OrganizationId = null) : IRequest<OperationResult<Guid>>;
