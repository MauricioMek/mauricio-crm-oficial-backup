using System.Text.Json;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.CustomFields.Commands.UpdateCustomFieldDefinition;

public record UpdateCustomFieldDefinitionCommand(
    Guid Id,
    string Label,
    bool IsRequired,
    List<string>? Options = null,
    string? DefaultValue = null) : IRequest<OperationResult<bool>>;

public class UpdateCustomFieldDefinitionCommandHandler(IApplicationDbContext context)
    : IRequestHandler<UpdateCustomFieldDefinitionCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(UpdateCustomFieldDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await context.CustomFieldDefinitions
            .FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken);

        if (definition is null)
        {
            return OperationResult<bool>.Failure(OperationError.NotFound($"Custom field definition with ID '{request.Id}' was not found."));
        }

        string? optionsJson = null;
        if (request.Options is { Count: > 0 })
        {
            optionsJson = JsonSerializer.Serialize(request.Options.Select(o => o.Trim()).ToList());
        }

        definition.Update(request.Label, request.IsRequired, optionsJson, request.DefaultValue);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
