namespace SaigonBite.Web.Services;

public sealed class MenuImageUploadService
{
    public const int MaxBytes = 800_000;
    private readonly IWebHostEnvironment _env;

    public MenuImageUploadService(IWebHostEnvironment env) => _env = env;

    public async Task<(bool Ok, string? PublicPath, string? Error)> SaveAsync(int menuItemId, IFormFile file)
    {
        if (file.Length == 0) return (false, null, "Empty file.");
        if (file.Length > MaxBytes) return (false, null, "Image must be 800 KB or smaller.");
        if (!ImageUploadValidation.TryNormalize(file, out var contentType, out var typeError))
            return (false, null, typeError);

        var ext = ImageUploadValidation.ExtensionFor(contentType);

        var dir = Path.Combine(_env.WebRootPath, "uploads", "menu");
        Directory.CreateDirectory(dir);
        var physical = Path.Combine(dir, $"{menuItemId}{ext}");
        foreach (var old in Directory.EnumerateFiles(dir, $"{menuItemId}.*"))
        {
            if (!string.Equals(old, physical, StringComparison.OrdinalIgnoreCase))
                File.Delete(old);
        }

        await using (var stream = File.Create(physical))
            await file.CopyToAsync(stream);

        return (true, $"/uploads/menu/{menuItemId}{ext}", null);
    }
}