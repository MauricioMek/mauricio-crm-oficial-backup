using M2K.Application.Features.Categories.CreateCategory;
using M2K.Application.Features.Categories.DeleteCategory;
using M2K.Application.Features.Categories.GetCategories;
using M2K.Application.Features.Categories.UpdateCategory;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/categories")]
[Authorize]
public sealed class CategoriesController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [RequirePermission(CrmPermissions.Products.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCategoriesQuery(), cancellationToken);
        return Ok(result.Value);
    }

    [HttpPost]
    [RequirePermission(CrmPermissions.Products.Create)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure) return Map(result.Error!);
        return Ok(new { id = result.Value });
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(CrmPermissions.Products.Update)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCategoryBody body, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UpdateCategoryCommand(id, body.Name, body.ImageUrl, body.DisplayOrder, body.IsActive), cancellationToken);
        if (result.IsFailure) return Map(result.Error!);
        return Ok(new { id });
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(CrmPermissions.Products.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteCategoryCommand(id), cancellationToken);
        if (result.IsFailure) return Map(result.Error!);
        return NoContent();
    }

    public sealed record UpdateCategoryBody(string Name, string? ImageUrl, int DisplayOrder, bool IsActive);

    private IActionResult Map(Foundation.Core.Models.OperationError error) => error.Code switch
    {
        "not_found" => NotFound(new { error = error.Code, message = error.Message }),
        "conflict" => Conflict(new { error = error.Code, message = error.Message }),
        "unauthorized" => Unauthorized(new { error = error.Code, message = error.Message }),
        _ => BadRequest(new { error = error.Code, message = error.Message })
    };
}
