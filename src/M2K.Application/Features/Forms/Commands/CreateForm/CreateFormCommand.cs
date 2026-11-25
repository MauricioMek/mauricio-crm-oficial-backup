using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Forms.Commands.CreateForm;

public record CreateFormCommand(
    string Title,
    string Slug,
    string FieldsJson,
    Guid? TargetPipelineId = null,
    Guid? TargetStageId = null) : IRequest<OperationResult<Guid>>;
