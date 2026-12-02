namespace SaigonBite.Web.Services;

public sealed class HubImageUploadService
{
    public const int MaxBytes = 1_200_000;
    private readonly IWebHostEnvironment _env;

    public HubImageUploadService(IWebHostEnvironment env) => _env = env;

    public async Task<(bool Ok, string? PublicPath, string? Error)> SaveAsync(int hubId, IFormFile file)
    {
        if (file.Length == 0) return (false, null, "Empty file.");
        if (file.Length > MaxBytes) return (false, null, "Image must be 1.2 MB or smaller.");
        if (!ImageUploadValidation.TryNormalize(file, out var contentType, out var typeError))
            return (false, null, typeError);

        var ext = ImageUploadValidation.ExtensionFor(contentType);
        var dir = Path.Combine(_env.WebRootPath, "uploads", "hubs");
        Directory.CreateDirectory(dir);
        var physical = Path.Combine(dir, $"{hubId}{ext}");
        foreach (var old in Directory.EnumerateFiles(dir, $"{hubId}.*"))
        {
            if (!string.Equals(old, physical, StringComparison.OrdinalIgnoreCase))
                File.Delete(old);
        }

        await using (var stream = File.Create(physical))
            await file.CopyToAsync(stream);

        return (true, $"/uploads/hubs/{hubId}{ext}", null);
    }
}