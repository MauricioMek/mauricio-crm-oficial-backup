namespace M2K.Application.Features.Categories;

public record CategoryDto(
    Guid Id,
    string Name,
    string? ImageUrl,
    int DisplayOrder,
    bool IsActive,
    int TotalProducts,
    int VisibleProducts,
    int MissingPhotosCount);
