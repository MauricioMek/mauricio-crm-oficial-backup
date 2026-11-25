using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Products;

namespace M2K_n8n_Saas.Storage;

/// <summary>
/// Stores product pictures under wwwroot/uploads/products/{tenantId}/. The file name is generated here (32 hex digits plus a
/// vetted extension), so the caller's file name never reaches the file system. Static files serve the folder publicly because
/// the pictures belong to the public catalog.
/// </summary>
public sealed class LocalProductImageStorage(IWebHostEnvironment environment, ILogger<LocalProductImageStorage> logger) : IProductImageStorage
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.Ordinal) { ".jpg", ".png", ".webp" };

    private string Root => Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "uploads", "products");

    public async Task<string> SaveAsync(Guid tenantId, string extension, Stream content, CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant is required.", nameof(tenantId));
        if (!AllowedExtensions.Contains(extension)) throw new ArgumentException("Extension is not allowed.", nameof(extension));

        var folder = Path.Combine(Root, tenantId.ToString("D"));
        Directory.CreateDirectory(folder);

        var name = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(folder, name);
        await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await content.CopyToAsync(file, cancellationToken);
        }

        return $"{ProductImageRules.UploadRoot}{tenantId:D}/{name}";
    }

    public Task DeleteAsync(Guid tenantId, string? url, CancellationToken cancellationToken)
    {
        // Only a file this storage produced for this very tenant can be removed; anything else is left alone.
        if (!ProductImageRules.IsOwnUpload(url, tenantId)) return Task.CompletedTask;

        var fileName = Path.GetFileName(url!);
        var path = Path.GetFullPath(Path.Combine(Root, tenantId.ToString("D"), fileName));
        var tenantFolder = Path.GetFullPath(Path.Combine(Root, tenantId.ToString("D"))) + Path.DirectorySeparatorChar;
        if (!path.StartsWith(tenantFolder, StringComparison.Ordinal)) return Task.CompletedTask;

        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException ex)
        {
            // An orphaned file is harmless; failing the user's save over it is not.
            logger.LogWarning(ex, "Could not delete product image {Path}", path);
        }

        return Task.CompletedTask;
    }
}
