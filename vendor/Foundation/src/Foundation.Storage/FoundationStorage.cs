using System.Security.Cryptography;

namespace Foundation.Storage.Models
{
    public sealed record StoreObjectRequest(
        string Key,
        Stream Content,
        string ContentType = "application/octet-stream");

    public sealed record StoredObject(
        string Key,
        long Length,
        string ContentType,
        string? Hash = null);

    public sealed record StoredObjectStream(
        string Key,
        Stream Content,
        long Length,
        string ContentType = "application/octet-stream");
}

namespace Foundation.Storage.Validation
{
    public sealed class FileValidationPolicy(
        long MaximumBytes = 50 * 1024 * 1024,
        ISet<string>? AllowedContentTypes = null)
    {
        public long MaximumBytes { get; } = MaximumBytes;
        public ISet<string>? AllowedContentTypes { get; } = AllowedContentTypes;

        public void Validate(string key, long length, string contentType)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Storage key is required.", nameof(key));
            if (length <= 0)
                throw new ArgumentException("File cannot be empty.", nameof(length));
            if (length > MaximumBytes)
                throw new ArgumentException($"File exceeds maximum allowed size of {MaximumBytes} bytes.", nameof(length));
            if (AllowedContentTypes is { Count: > 0 } && !AllowedContentTypes.Contains(contentType))
                throw new ArgumentException($"Content type '{contentType}' is not allowed.", nameof(contentType));
        }
    }
}

namespace Foundation.Storage.Abstractions
{
    using Foundation.Storage.Models;

    public interface IObjectStorage
    {
        Task<StoredObject> StoreAsync(StoreObjectRequest request, CancellationToken cancellationToken = default);
        Task<StoredObjectStream?> OpenReadAsync(string key, CancellationToken cancellationToken = default);
        Task DeleteAsync(string key, CancellationToken cancellationToken = default);
    }
}

namespace Foundation.Storage.Providers
{
    using Foundation.Storage.Abstractions;
    using Foundation.Storage.Models;

    public sealed class LocalObjectStorage : IObjectStorage
    {
        private readonly string _rootPath;

        public LocalObjectStorage(string rootPath)
        {
            _rootPath = Path.GetFullPath(rootPath);
            Directory.CreateDirectory(_rootPath);
        }

        public async Task<StoredObject> StoreAsync(StoreObjectRequest request, CancellationToken cancellationToken = default)
        {
            var fullPath = ResolveSafePath(request.Key);
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            using var sha256 = SHA256.Create();
            await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
            var buffer = new byte[81920];
            long totalBytes = 0;
            int read;
            while ((read = await request.Content.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                sha256.TransformBlock(buffer, 0, read, null, 0);
                totalBytes += read;
            }
            sha256.TransformFinalBlock([], 0, 0);
            var hashHex = Convert.ToHexString(sha256.Hash ?? []).ToLowerInvariant();

            return new StoredObject(request.Key, totalBytes, request.ContentType, hashHex);
        }

        public Task<StoredObjectStream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
        {
            var fullPath = ResolveSafePath(key);
            if (!File.Exists(fullPath))
                return Task.FromResult<StoredObjectStream?>(null);

            var info = new FileInfo(fullPath);
            var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return Task.FromResult<StoredObjectStream?>(new StoredObjectStream(key, stream, info.Length));
        }

        public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            var fullPath = ResolveSafePath(key);
            if (File.Exists(fullPath))
                File.Delete(fullPath);
            return Task.CompletedTask;
        }

        private string ResolveSafePath(string key)
        {
            var normalized = key.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(_rootPath, normalized));
            if (!fullPath.StartsWith(_rootPath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Invalid storage key path traversal attempt.");
            return fullPath;
        }
    }
}
