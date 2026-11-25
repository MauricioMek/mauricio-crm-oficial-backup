using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Forms.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Forms.Public.GetPublicForm;

public record GetPublicFormQuery(string Token) : IRequest<OperationResult<PublicFormDefinitionDto>>;

public class GetPublicFormQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetPublicFormQuery, OperationResult<PublicFormDefinitionDto>>
{
    public async Task<OperationResult<PublicFormDefinitionDto>> Handle(
        GetPublicFormQuery request,
        CancellationToken cancellationToken)
    {
        var token = request.Token.Trim();
        var form = await db.Forms
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.PublicToken == token && f.IsActive, cancellationToken);

        if (form == null)
        {
            return OperationResult<PublicFormDefinitionDto>.Failure(OperationError.NotFound("Form not found or is currently inactive."));
        }

        var dto = new PublicFormDefinitionDto(
            form.Title,
            form.Slug,
            form.PublicToken,
            form.FieldsJson);

        return OperationResult<PublicFormDefinitionDto>.Success(dto);
    }
}
