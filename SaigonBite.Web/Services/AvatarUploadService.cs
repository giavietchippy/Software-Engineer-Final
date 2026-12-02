namespace SaigonBite.Web.Services;

public sealed class AvatarUploadService
{
    public const int MaxBytes = 512_000;
    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp", "image/gif"
    };

    private readonly IWebHostEnvironment _env;

    public AvatarUploadService(IWebHostEnvironment env) => _env = env;

    public async Task<(bool Ok, string? PublicPath, string? Error)> SaveAsync(int userId, IFormFile file)
    {
        if (file.Length == 0) return (false, null, "Empty file.");
        if (file.Length > MaxBytes) return (false, null, "Image must be 512 KB or smaller.");
        if (!Allowed.Contains(file.ContentType))
            return (false, null, "Use JPEG, PNG, WebP, or GIF.");

        var ext = file.ContentType switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            "image/gif" => ".gif",
            _ => ".jpg"
        };

        var dir = Path.Combine(_env.WebRootPath, "uploads", "avatars");
        Directory.CreateDirectory(dir);
        var physical = Path.Combine(dir, $"{userId}{ext}");
        foreach (var old in Directory.EnumerateFiles(dir, $"{userId}.*"))
        {
            if (!string.Equals(old, physical, StringComparison.OrdinalIgnoreCase))
                File.Delete(old);
        }

        await using (var stream = File.Create(physical))
            await file.CopyToAsync(stream);

        return (true, $"/uploads/avatars/{userId}{ext}", null);
    }
}