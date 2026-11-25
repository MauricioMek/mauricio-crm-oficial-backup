using System.Text.Json;
using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Forms.DTOs;
using M2K.Domain.Entities;
using M2K.Domain.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Forms.Public.SubmitPublicForm;

public record SubmitPublicFormCommand(
    string Token,
    Dictionary<string, string> Data) : IRequest<OperationResult<PublicFormSubmitResultDto>>;

public class SubmitPublicFormCommandHandler(
    IApplicationDbContext db,
    IClock clock) : IRequestHandler<SubmitPublicFormCommand, OperationResult<PublicFormSubmitResultDto>>
{
    public async Task<OperationResult<PublicFormSubmitResultDto>> Handle(
        SubmitPublicFormCommand request,
        CancellationToken cancellationToken)
    {
        var token = request.Token.Trim();
        var form = await db.Forms
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(f => f.PublicToken == token && f.IsActive, cancellationToken);

        if (form == null)
        {
            return OperationResult<PublicFormSubmitResultDto>.Failure(
                OperationError.NotFound("Form not found or is currently inactive."));
        }

        // The endpoint is anonymous: bound the payload so it cannot be used to store arbitrary bulk data.
        if (request.Data.Count > MaxFields
            || request.Data.Any(kvp => kvp.Key.Length > MaxKeyLength || (kvp.Value?.Length ?? 0) > MaxValueLength))
        {
            return OperationResult<PublicFormSubmitResultDto>.Failure(
                OperationError.Validation("Submitted data exceeds the allowed size."));
        }

        // Validate required fields if fields schema exists
        if (!string.IsNullOrWhiteSpace(form.FieldsJson))
        {
            try
            {
                var fields = JsonSerializer.Deserialize<List<CrmFormFieldDefinition>>(
                    form.FieldsJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (fields != null)
                {
                    foreach (var field in fields.Where(f => f.Required))
                    {
                        var provided = request.Data.Any(kvp =>
                            (string.Equals(kvp.Key, field.Id, StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(kvp.Key, field.Label, StringComparison.OrdinalIgnoreCase)) &&
                            !string.IsNullOrWhiteSpace(kvp.Value));

                        if (!provided)
                        {
                            return OperationResult<PublicFormSubmitResultDto>.Failure(
                                OperationError.Validation($"Required field '{field.Label}' was not provided."));
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // If fieldsJson is custom format, continue
            }
        }

        // Extract lead fields
        string? name = FindValue(request.Data, "name", "nome", "fullname", "nomecompleto", "contactname");
        string? email = FindValue(request.Data, "email", "e-mail", "mail");
        string? phone = FindValue(request.Data, "phone", "telefone", "whatsapp", "tel", "celular");
        string? company = FindValue(request.Data, "company", "empresa", "companyname", "nomeempresa");

        if (string.IsNullOrWhiteSpace(name))
        {
            // Pick first non-empty value or fallback to form title
            name = request.Data.Values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))
                   ?? $"Lead Capturado via {form.Title}";
        }

        string? message = FindValue(request.Data, "message", "mensagem", "notes", "observacoes", "observações");

        var lead = new Lead(name.Trim(), email?.Trim(), phone?.Trim(), company?.Trim(), source: "web_form")
        {
            TenantId = form.TenantId
        };
        if (!string.IsNullOrWhiteSpace(message))
        {
            lead.UpdateDetails(lead.Name, email?.Trim(), phone?.Trim(), company?.Trim(), message);
        }
        db.Leads.Add(lead);

        var payloadJson = JsonSerializer.Serialize(request.Data);
        var submission = new FormSubmission(form.Id, clock.UtcNow, payloadJson, lead.Id)
        {
            TenantId = form.TenantId
        };
        db.FormSubmissions.Add(submission);

        form.IncrementSubmissionsCount();
        await db.SaveChangesAsync(cancellationToken);

        return OperationResult<PublicFormSubmitResultDto>.Success(
            new PublicFormSubmitResultDto(submission.Id, lead.Id, "Form submitted successfully."));
    }

    private const int MaxFields = 30;
    private const int MaxKeyLength = 100;
    private const int MaxValueLength = 2000;

    private static string? FindValue(Dictionary<string, string> data, params string[] keys)
    {
        foreach (var key in keys)
        {
            var match = data.FirstOrDefault(kvp => string.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(match.Value))
            {
                return match.Value;
            }
        }
        return null;
    }
}
