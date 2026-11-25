using System.Text.Json;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.CustomFields.Commands.SetEntityCustomFields;

public record SetEntityCustomFieldsCommand(
    string EntityType,
    Guid EntityId,
    Dictionary<string, string?> Values) : IRequest<OperationResult<bool>>;

public class SetEntityCustomFieldsCommandHandler(IApplicationDbContext context)
    : IRequestHandler<SetEntityCustomFieldsCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(SetEntityCustomFieldsCommand request, CancellationToken cancellationToken)
    {
        var entityType = request.EntityType.Trim().ToLowerInvariant();
        var definitions = await context.CustomFieldDefinitions
            .Where(d => d.EntityType.ToLower() == entityType)
            .ToListAsync(cancellationToken);

        if (definitions.Count == 0)
        {
            return OperationResult<bool>.Success(true);
        }

        // Validate required fields
        foreach (var def in definitions.Where(d => d.IsRequired))
        {
            var hasValue = request.Values.TryGetValue(def.FieldKey, out var val) && !string.IsNullOrWhiteSpace(val);
            if (!hasValue && string.IsNullOrWhiteSpace(def.DefaultValue))
            {
                return OperationResult<bool>.Failure(OperationError.Validation($"Field '{def.Label}' ({def.FieldKey}) is required."));
            }
        }

        var existingValues = await context.CustomFieldValues
            .Where(v => v.EntityType.ToLower() == entityType && v.EntityId == request.EntityId)
            .ToListAsync(cancellationToken);

        foreach (var (key, rawValue) in request.Values)
        {
            var def = definitions.FirstOrDefault(d => d.FieldKey.Equals(key.Trim(), StringComparison.OrdinalIgnoreCase));
            if (def == null) continue;

            var val = string.IsNullOrWhiteSpace(rawValue) ? def.DefaultValue : rawValue.Trim();

            // Validate type
            if (!string.IsNullOrWhiteSpace(val))
            {
                switch (def.DataType)
                {
                    case CustomFieldType.Number:
                        if (!decimal.TryParse(val, out _))
                            return OperationResult<bool>.Failure(OperationError.Validation($"Field '{def.Label}' must be a valid number."));
                        break;
                    case CustomFieldType.Date:
                        if (!DateTime.TryParse(val, out _))
                            return OperationResult<bool>.Failure(OperationError.Validation($"Field '{def.Label}' must be a valid date."));
                        break;
                    case CustomFieldType.Boolean:
                        if (!bool.TryParse(val, out _))
                            return OperationResult<bool>.Failure(OperationError.Validation($"Field '{def.Label}' must be true or false."));
                        break;
                    case CustomFieldType.Select:
                        if (!string.IsNullOrWhiteSpace(def.OptionsJson))
                        {
                            var options = JsonSerializer.Deserialize<List<string>>(def.OptionsJson) ?? [];
                            if (options.Count > 0 && !options.Contains(val, StringComparer.OrdinalIgnoreCase))
                            {
                                return OperationResult<bool>.Failure(OperationError.Validation($"Value '{val}' is not valid for field '{def.Label}'."));
                            }
                        }
                        break;
                }
            }

            var record = existingValues.FirstOrDefault(v => v.DefinitionId == def.Id);
            if (record != null)
            {
                record.SetValue(val);
            }
            else
            {
                var newRecord = new CustomFieldValue(def.Id, request.EntityType, request.EntityId, val);
                context.CustomFieldValues.Add(newRecord);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        return OperationResult<bool>.Success(true);
    }
}
