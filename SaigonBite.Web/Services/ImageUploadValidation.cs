namespace SaigonBite.Web.Services;

internal static class ImageUploadValidation
{
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/pjpeg", "image/png", "image/webp", "image/gif"
    };

    internal static bool TryNormalize(IFormFile file, out string normalizedContentType, out string? error)
    {
        normalizedContentType = file.ContentType ?? string.Empty;
        if (AllowedTypes.Contains(normalizedContentType))
        {
            error = null;
            return true;
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        normalizedContentType = ext switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => normalizedContentType
        };

        if (AllowedTypes.Contains(normalizedContentType))
        {
            error = null;
            return true;
        }

        if (string.Equals(file.ContentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase)
            && ext is ".jpg" or ".jpeg" or ".png" or ".webp" or ".gif")
        {
            error = null;
            return true;
        }

        error = "Use JPEG, PNG, WebP, or GIF.";
        return false;
    }

    internal static string ExtensionFor(string normalizedContentType) =>
        normalizedContentType.ToLowerInvariant() switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            "image/gif" => ".gif",
            _ => ".jpg"
        };
}