using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Categories.DeleteCategory;

public record DeleteCategoryCommand(Guid Id) : IRequest<OperationResult>;

public class DeleteCategoryCommandHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<DeleteCategoryCommand, OperationResult>
{
    public async Task<OperationResult> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is null)
            return OperationResult.Failure(OperationError.Unauthorized("A valid tenant context is required."));

        var category = await db.ProductCategories.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);
        if (category is null)
            return OperationResult.Failure(OperationError.NotFound("Categoria não encontrada."));

        var linked = await db.Products.Where(p => p.CategoryId == category.Id).ToListAsync(cancellationToken);
        foreach (var product in linked) product.ClearCategoryLink();
        db.ProductCategories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }
}
