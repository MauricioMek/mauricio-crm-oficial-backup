using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.CustomFields.Commands.DeleteCustomFieldDefinition;

public record DeleteCustomFieldDefinitionCommand(Guid Id) : IRequest<OperationResult<bool>>;

public class DeleteCustomFieldDefinitionCommandHandler(IApplicationDbContext context)
    : IRequestHandler<DeleteCustomFieldDefinitionCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(DeleteCustomFieldDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await context.CustomFieldDefinitions
            .FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken);

        if (definition is null)
        {
            return OperationResult<bool>.Failure(OperationError.NotFound($"Custom field definition with ID '{request.Id}' was not found."));
        }

        // Delete all stored values for this definition
        var values = await context.CustomFieldValues
            .Where(v => v.DefinitionId == request.Id)
            .ToListAsync(cancellationToken);

        if (values.Count > 0)
        {
            context.CustomFieldValues.RemoveRange(values);
        }

        context.CustomFieldDefinitions.Remove(definition);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
