using System.Text.Json;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.CustomFields.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.CustomFields.Queries.GetCustomFieldDefinitions;

public record GetCustomFieldDefinitionsQuery(string? EntityType = null)
    : IRequest<OperationResult<List<CustomFieldDefinitionDto>>>;

public class GetCustomFieldDefinitionsQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetCustomFieldDefinitionsQuery, OperationResult<List<CustomFieldDefinitionDto>>>
{
    public async Task<OperationResult<List<CustomFieldDefinitionDto>>> Handle(
        GetCustomFieldDefinitionsQuery request,
        CancellationToken cancellationToken)
    {
        var query = context.CustomFieldDefinitions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.EntityType))
        {
            var entity = request.EntityType.Trim().ToLowerInvariant();
            query = query.Where(d => d.EntityType.ToLower() == entity);
        }

        var list = await query.OrderBy(d => d.Label).ToListAsync(cancellationToken);

        var result = list.Select(d =>
        {
            List<string>? options = null;
            if (!string.IsNullOrWhiteSpace(d.OptionsJson))
            {
                try
                {
                    options = JsonSerializer.Deserialize<List<string>>(d.OptionsJson);
                }
                catch
                {
                    options = null;
                }
            }

            return new CustomFieldDefinitionDto(
                d.Id,
                d.EntityType,
                d.FieldKey,
                d.Label,
                d.DataType,
                d.IsRequired,
                options,
                d.DefaultValue,
                d.CreatedAtUtc);
        }).ToList();

        return OperationResult<List<CustomFieldDefinitionDto>>.Success(result);
    }
}
