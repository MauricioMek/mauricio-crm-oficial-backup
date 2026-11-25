namespace M2K.Application.Features.Forms.DTOs;

public record FormSummaryDto(
    Guid Id,
    string Title,
    string Slug,
    string PublicToken,
    bool IsActive,
    int SubmissionsCount,
    Guid? TargetPipelineId,
    Guid? TargetStageId,
    DateTimeOffset CreatedAtUtc);

public record FormDetailDto(
    Guid Id,
    string Title,
    string Slug,
    string PublicToken,
    bool IsActive,
    int SubmissionsCount,
    Guid? TargetPipelineId,
    Guid? TargetStageId,
    string FieldsJson,
    DateTimeOffset CreatedAtUtc,
    string? CreatedBy,
    DateTimeOffset? UpdatedAtUtc,
    string? UpdatedBy);

public record FormSubmissionDto(
    Guid Id,
    Guid FormId,
    DateTimeOffset SubmittedAtUtc,
    string PayloadJson,
    Guid? CreatedLeadId);

public record PublicFormDefinitionDto(
    string Title,
    string Slug,
    string PublicToken,
    string FieldsJson);

public record PublicFormSubmitResultDto(
    Guid SubmissionId,
    Guid LeadId,
    string Message);
