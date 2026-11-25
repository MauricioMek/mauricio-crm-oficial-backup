using System.Text.RegularExpressions;

namespace M2K.Application.Features.Products;

/// <summary>
/// Security rules for product pictures. A file is accepted only when the extension, the declared MIME type and the
/// real file signature (magic bytes) agree, so a renamed script or an SVG with embedded markup never gets published.
/// </summary>
public static partial class ProductImageRules
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public const string UploadRoot = "/uploads/products/";

    private static readonly Dictionary<string, string> MimeByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    /// <summary>Header bytes the signature check needs.</summary>
    public const int HeaderLength = 12;

    /// <summary>Returns the normalized extension (".jpg", ".png", ".webp") or an error message.</summary>
    public static string? Validate(string? fileName, string? contentType, long length, ReadOnlySpan<byte> header, out string extension)
    {
        extension = string.Empty;
        if (length <= 0) return "Envie um arquivo de imagem não vazio.";
        if (length > MaxBytes) return $"A imagem passa de {MaxBytes / (1024 * 1024)} MB.";

        var ext = Path.GetExtension(Path.GetFileName(fileName ?? string.Empty));
        if (string.IsNullOrEmpty(ext) || !MimeByExtension.TryGetValue(ext, out var expectedMime))
            return "Formato não permitido. Use JPG, PNG ou WEBP.";

        var mime = (contentType ?? string.Empty).Split(';')[0].Trim().ToLowerInvariant();
        if (mime == "image/jpg") mime = "image/jpeg";
        if (mime != expectedMime) return "O tipo do arquivo não confere com a extensão.";

        if (!SignatureMatches(expectedMime, header)) return "O conteúdo do arquivo não é uma imagem válida.";

        extension = ext.ToLowerInvariant() == ".jpeg" ? ".jpg" : ext.ToLowerInvariant();
        return null;
    }

    public static bool SignatureMatches(string mime, ReadOnlySpan<byte> header) => mime switch
    {
        "image/jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
        "image/png" => header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        "image/webp" => header.Length >= 12
            && header[..4].SequenceEqual("RIFF"u8)
            && header[8..12].SequenceEqual("WEBP"u8),
        _ => false
    };

    /// <summary>
    /// An image URL is accepted when empty, an upload of the SAME tenant, or an absolute https URL without credentials.
    /// Other tenants' uploads, other paths, http, data: and javascript: URLs are refused.
    /// </summary>
    public static bool TryNormalizeUrl(string? raw, Guid tenantId, int maxLength, out string? normalized, out string? error)
    {
        normalized = null;
        error = null;
        var url = raw?.Trim();
        if (string.IsNullOrEmpty(url)) return true;

        if (url.Length > maxLength)
        {
            error = $"A URL da imagem passa de {maxLength} caracteres.";
            return false;
        }

        if (url.StartsWith('/'))
        {
            var prefix = $"{UploadRoot}{tenantId:D}/";
            if (url.StartsWith(prefix, StringComparison.Ordinal) && OwnFileName().IsMatch(url[prefix.Length..]))
            {
                normalized = url;
                return true;
            }

            error = "A imagem precisa ser um upload desta empresa ou uma URL https.";
            return false;
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && string.IsNullOrEmpty(uri.UserInfo))
        {
            normalized = uri.AbsoluteUri;
            return true;
        }

        error = "A imagem precisa ser um upload desta empresa ou uma URL https.";
        return false;
    }

    /// <summary>File name produced by the storage: 32 hex digits plus a safe extension.</summary>
    [GeneratedRegex(@"^[0-9a-f]{32}\.(jpg|png|webp)$", RegexOptions.CultureInvariant)]
    private static partial Regex OwnFileName();

    public static bool IsOwnUpload(string? url, Guid tenantId) =>
        TryNormalizeUrl(url, tenantId, 2048, out var normalized, out _) && normalized is not null && normalized.StartsWith(UploadRoot, StringComparison.Ordinal);
}
