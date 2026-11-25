using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Categories.UpdateCategory;

public record UpdateCategoryCommand(Guid Id, string Name, string? ImageUrl, int DisplayOrder, bool IsActive) : IRequest<OperationResult>;

public class UpdateCategoryCommandHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<UpdateCategoryCommand, OperationResult>
{
    public async Task<OperationResult> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is null)
            return OperationResult.Failure(OperationError.Unauthorized("A valid tenant context is required."));

        var category = await db.ProductCategories.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);
        if (category is null)
            return OperationResult.Failure(OperationError.NotFound("Categoria não encontrada."));

        var name = (request.Name ?? "").Trim();
        if (await db.ProductCategories.AnyAsync(c => c.Id != request.Id && c.Name.ToLower() == name.ToLower(), cancellationToken))
            return OperationResult.Failure(OperationError.Conflict("Já existe uma categoria com esse nome."));

        try { category.Update(name, request.ImageUrl, request.DisplayOrder); }
        catch (DomainException ex) { return OperationResult.Failure(OperationError.Validation(ex.Message)); }
        category.SetActive(request.IsActive);

        var linked = await db.Products.Where(p => p.CategoryId == category.Id).ToListAsync(cancellationToken);
        foreach (var product in linked) product.AssignCategory(category.Id, category.Name);

        await db.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }
}
