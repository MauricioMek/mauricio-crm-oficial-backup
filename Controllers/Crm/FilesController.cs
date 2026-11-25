using M2K.Application.Features.Files.Commands.DeleteAttachment;
using M2K.Application.Features.Files.Commands.UploadAttachment;
using M2K.Application.Features.Files.Queries.GetAttachmentDownload;
using M2K.Application.Features.Files.Queries.GetAttachments;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/files")]
[Authorize]
public sealed class FilesController(ISender mediator) : ControllerBase
{
    [HttpPost("upload")]
    [RequirePermission(CrmPermissions.Files.Upload)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(
        [FromForm] IFormFile file,
        [FromForm] string? targetEntityType = null,
        [FromForm] Guid? targetEntityId = null,
        [FromForm] string? description = null,
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "validation_error", message = "A valid non-empty file is required." });
        }

        await using var stream = file.OpenReadStream();
        var command = new UploadAttachmentCommand(
            file.FileName,
            file.ContentType,
            stream,
            file.Length,
            targetEntityType,
            targetEntityId,
            description);

        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpGet]
    [RequirePermission(CrmPermissions.Files.Read)]
    public async Task<IActionResult> GetFiles(
        [FromQuery] string? targetEntityType = null,
        [FromQuery] Guid? targetEntityId = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetAttachmentsQuery(targetEntityType, targetEntityId, pageNumber, pageSize);
        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpGet("{id:guid}/download")]
    [RequirePermission(CrmPermissions.Files.Read)]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAttachmentDownloadQuery(id), cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        var download = result.Value!;
        return File(download.ContentStream, download.ContentType, download.FileName);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(CrmPermissions.Files.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteAttachmentCommand(id), cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Attachment deleted successfully." });
    }
}
