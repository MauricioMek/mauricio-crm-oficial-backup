using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Contacts.Commands.UpdateContact;

public record UpdateContactCommand(
    Guid Id,
    string Name,
    string? Email,
    string? Phone,
    Guid? OrganizationId = null) : IRequest<OperationResult<Unit>>;
