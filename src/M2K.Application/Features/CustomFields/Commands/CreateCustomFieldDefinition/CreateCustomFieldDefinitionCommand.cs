using System.Text.Json;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.CustomFields.Commands.CreateCustomFieldDefinition;

public record CreateCustomFieldDefinitionCommand(
    string EntityType,
    string FieldKey,
    string Label,
    CustomFieldType DataType,
    bool IsRequired = false,
    List<string>? Options = null,
    string? DefaultValue = null) : IRequest<OperationResult<Guid>>;

public class CreateCustomFieldDefinitionCommandHandler(IApplicationDbContext context)
    : IRequestHandler<CreateCustomFieldDefinitionCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateCustomFieldDefinitionCommand request, CancellationToken cancellationToken)
    {
        var normalizedKey = request.FieldKey.Trim().ToLowerInvariant();
        var normalizedEntity = request.EntityType.Trim();

        var exists = await context.CustomFieldDefinitions
            .AnyAsync(d => d.EntityType.ToLower() == normalizedEntity.ToLower() && d.FieldKey == normalizedKey, cancellationToken);

        if (exists)
        {
            return OperationResult<Guid>.Failure(OperationError.Conflict($"Custom field '{normalizedKey}' already exists for entity '{normalizedEntity}'."));
        }

        string? optionsJson = null;
        if (request.Options is { Count: > 0 })
        {
            optionsJson = JsonSerializer.Serialize(request.Options.Select(o => o.Trim()).ToList());
        }

        var definition = new CustomFieldDefinition(
            normalizedEntity,
            normalizedKey,
            request.Label,
            request.DataType,
            request.IsRequired,
            optionsJson,
            request.DefaultValue);

        context.CustomFieldDefinitions.Add(definition);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<Guid>.Success(definition.Id);
    }
}
