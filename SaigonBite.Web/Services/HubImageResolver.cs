namespace SaigonBite.Web.Services;

/// <summary>Uploaded hub photo first, then wwwroot/images/hubs/{id}.* (same as customer site.js).</summary>
public sealed class HubImageResolver
{
    private static readonly string[] Extensions = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly IWebHostEnvironment _env;

    public HubImageResolver(IWebHostEnvironment env) => _env = env;

    public string ResolveDisplayPath(int hubId, string? imageUrl)
    {
        if (TryUploadPath(imageUrl, out var upload)) return upload;

        var hubDir = Path.Combine(_env.WebRootPath, "images", "hubs");
        var id = hubId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var ext in Extensions)
        {
            var physical = Path.Combine(hubDir, id + ext);
            if (File.Exists(physical)) return $"/images/hubs/{id}{ext}";
        }

        return imageUrl?.Trim() ?? string.Empty;
    }

    private bool TryUploadPath(string? imageUrl, out string path)
    {
        path = string.Empty;
        var trimmed = imageUrl?.Trim();
        if (string.IsNullOrEmpty(trimmed) || !trimmed.StartsWith('/')) return false;

        var relative = trimmed.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var physical = Path.Combine(_env.WebRootPath, relative);
        if (!File.Exists(physical)) return false;

        path = trimmed;
        return true;
    }
}