using M2K.Application.Features.Communication.Commands.CreateMessageTemplate;
using M2K.Application.Features.Communication.Commands.DeleteMessageTemplate;
using M2K.Application.Features.Communication.Commands.ReceiveInboundMessage;
using M2K.Application.Features.Communication.Commands.SendMessage;
using M2K.Application.Features.Communication.Queries.GetInboxMessages;
using M2K.Application.Features.Communication.Queries.GetMessageTemplates;
using M2K.Domain.Enums;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/communication")]
[Authorize]
public sealed class CommunicationController(ISender mediator) : ControllerBase
{
    [HttpPost("send")]
    [HttpPost("messages/send")]
    [RequirePermission(CrmPermissions.Communication.Write)]
    public async Task<IActionResult> SendMessage(
        [FromBody] SendMessageCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(new { id = result.Value, message = "Message sent successfully." });
    }

    [HttpPost("inbound")]
    [HttpPost("messages/inbound")]
    [RequirePermission(CrmPermissions.Communication.Write)]
    public async Task<IActionResult> ReceiveInbound(
        [FromBody] ReceiveInboundMessageCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(new { id = result.Value, message = "Inbound message recorded successfully." });
    }

    [HttpGet("messages")]
    [HttpGet("inbox")]
    [RequirePermission(CrmPermissions.Communication.Read)]
    public async Task<IActionResult> GetMessages(
        [FromQuery] CommunicationChannel? channel = null,
        [FromQuery] Guid? contactId = null,
        [FromQuery] Guid? leadId = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken cancellationToken = default)
    {
        var query = new GetInboxMessagesQuery(channel, contactId, leadId, pageNumber, pageSize);
        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpGet("templates")]
    [RequirePermission(CrmPermissions.Communication.Read)]
    public async Task<IActionResult> GetTemplates(
        [FromQuery] CommunicationChannel? channel = null,
        CancellationToken cancellationToken = default)
    {
        var query = new GetMessageTemplatesQuery(channel);
        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost("templates")]
    [RequirePermission(CrmPermissions.Communication.Templates)]
    public async Task<IActionResult> CreateTemplate(
        [FromBody] CreateMessageTemplateCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "conflict")
            {
                return Conflict(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { id = result.Value, message = "Message template created successfully." });
    }

    [HttpDelete("templates/{id:guid}")]
    [RequirePermission(CrmPermissions.Communication.Templates)]
    public async Task<IActionResult> DeleteTemplate(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteMessageTemplateCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Message template deleted successfully." });
    }
}
