using System.Globalization;
using System.Text;

namespace SaigonBite.Web.Services;

/// <summary>
/// Same rules as customer menu photos: uploaded URL first, then wwwroot/images/menu by id or slugged name.
/// </summary>
public sealed class MenuImageResolver
{
    private static readonly string[] Extensions = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly IWebHostEnvironment _env;

    public MenuImageResolver(IWebHostEnvironment env) => _env = env;

    public string ResolveDisplayPath(int menuItemId, string name, string? imageUrl)
    {
        if (TryUploadPath(imageUrl, out var upload)) return upload;

        var menuDir = Path.Combine(_env.WebRootPath, "images", "menu");
        var byId = FindOnDisk(menuDir, menuItemId.ToString(CultureInfo.InvariantCulture));
        if (byId is not null) return byId;

        var slug = Slug(name);
        if (slug.Length > 0)
        {
            var byName = FindOnDisk(menuDir, slug);
            if (byName is not null) return byName;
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

    private static string? FindOnDisk(string menuDir, string baseName)
    {
        if (!Directory.Exists(menuDir)) return null;
        foreach (var ext in Extensions)
        {
            var physical = Path.Combine(menuDir, baseName + ext);
            if (File.Exists(physical)) return $"/images/menu/{baseName}{ext}";
        }
        return null;
    }

  internal static string Slug(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.NonSpacingMark) continue;
            if (ch is 'đ' or '\u0111') { sb.Append('d'); continue; }
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (ch is ' ' or '-' or '_') sb.Append('-');
        }
        var raw = sb.ToString();
        while (raw.Contains("--", StringComparison.Ordinal)) raw = raw.Replace("--", "-", StringComparison.Ordinal);
        return raw.Trim('-');
    }
}