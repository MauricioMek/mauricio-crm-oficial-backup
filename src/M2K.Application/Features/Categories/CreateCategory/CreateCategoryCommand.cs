using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Categories.CreateCategory;

public record CreateCategoryCommand(string Name, string? ImageUrl = null, int DisplayOrder = 0) : IRequest<OperationResult<Guid>>;

public class CreateCategoryCommandHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<CreateCategoryCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is null)
            return OperationResult<Guid>.Failure(OperationError.Unauthorized("A valid tenant context is required."));

        var name = (request.Name ?? "").Trim();
        if (await db.ProductCategories.AnyAsync(c => c.Name.ToLower() == name.ToLower(), cancellationToken))
            return OperationResult<Guid>.Failure(OperationError.Conflict("Já existe uma categoria com esse nome."));

        ProductCategory category;
        try { category = new ProductCategory(name, request.ImageUrl, request.DisplayOrder); }
        catch (DomainException ex) { return OperationResult<Guid>.Failure(OperationError.Validation(ex.Message)); }

        db.ProductCategories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return OperationResult<Guid>.Success(category.Id);
    }
}
