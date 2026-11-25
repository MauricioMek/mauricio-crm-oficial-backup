using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Leads.Public.CreatePublicLead;

public record CreatePublicLeadCommand(
    Guid TenantId,
    string Name,
    string? Email = null,
    string? Phone = null,
    string? Source = null,
    string? Notes = null) : IRequest<OperationResult<Guid>>;

