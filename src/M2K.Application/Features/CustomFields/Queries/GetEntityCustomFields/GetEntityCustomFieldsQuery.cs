using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.CustomFields.Queries.GetEntityCustomFields;

public record GetEntityCustomFieldsQuery(string EntityType, Guid EntityId)
    : IRequest<OperationResult<Dictionary<string, string?>>>;

public class GetEntityCustomFieldsQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetEntityCustomFieldsQuery, OperationResult<Dictionary<string, string?>>>
{
    public async Task<OperationResult<Dictionary<string, string?>>> Handle(
        GetEntityCustomFieldsQuery request,
        CancellationToken cancellationToken)
    {
        var entityType = request.EntityType.Trim().ToLowerInvariant();

        var definitions = await context.CustomFieldDefinitions
            .AsNoTracking()
            .Where(d => d.EntityType.ToLower() == entityType)
            .ToListAsync(cancellationToken);

        var values = await context.CustomFieldValues
            .AsNoTracking()
            .Where(v => v.EntityType.ToLower() == entityType && v.EntityId == request.EntityId)
            .ToListAsync(cancellationToken);

        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var def in definitions)
        {
            var matchedVal = values.FirstOrDefault(v => v.DefinitionId == def.Id);
            result[def.FieldKey] = matchedVal?.Value ?? def.DefaultValue;
        }

        return OperationResult<Dictionary<string, string?>>.Success(result);
    }
}
