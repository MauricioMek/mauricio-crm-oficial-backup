namespace M2K.Application.Common.Interfaces;

/// <summary>Public storage for product pictures. Files are namespaced by tenant and named by the system, never by the caller.</summary>
public interface IProductImageStorage
{
    /// <summary>Stores the (already validated) image and returns its public URL.</summary>
    Task<string> SaveAsync(Guid tenantId, string extension, Stream content, CancellationToken cancellationToken);

    /// <summary>Removes a previously stored image. Anything that is not an own-tenant upload is ignored.</summary>
    Task DeleteAsync(Guid tenantId, string? url, CancellationToken cancellationToken);
}
