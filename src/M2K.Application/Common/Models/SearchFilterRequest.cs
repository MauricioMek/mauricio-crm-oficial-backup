namespace M2K.Application.Common.Models;

/// <summary>
/// Extends pagination with optional search term and sort criteria.
/// </summary>
public record SearchFilterRequest : PagedRequest
{
    public string? SearchTerm { get; init; }
    public string? SortBy { get; init; }
    public bool IsDescending { get; init; }
}
