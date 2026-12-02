namespace SaigonBite.Web.Services;

public sealed class ChatUploadService
{
    public const int MaxBytes = 2_000_000;
    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp", "image/gif", "application/pdf"
    };

    private readonly IWebHostEnvironment _env;

    public ChatUploadService(IWebHostEnvironment env) => _env = env;

    public async Task<(bool Ok, string? PublicPath, string? Error)> SaveAsync(int fromUserId, IFormFile file)
    {
        if (file.Length == 0) return (false, null, "Empty file.");
        if (file.Length > MaxBytes) return (false, null, "File must be 2 MB or smaller.");
        if (!Allowed.Contains(file.ContentType))
            return (false, null, "Use JPEG, PNG, WebP, GIF, or PDF.");

        var ext = file.ContentType switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            "image/gif" => ".gif",
            "application/pdf" => ".pdf",
            _ => ".jpg"
        };

        var name = $"{fromUserId}_{Guid.NewGuid():N}{ext}";
        var dir = Path.Combine(_env.WebRootPath, "uploads", "chat");
        Directory.CreateDirectory(dir);
        var physical = Path.Combine(dir, name);
        await using (var stream = File.Create(physical))
            await file.CopyToAsync(stream);

        return (true, $"/uploads/chat/{name}", null);
    }
}