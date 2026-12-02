using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using SaigonBite.Web.Data;

namespace SaigonBite.Web.Services;

internal static class CatalogServiceFactory
{
    internal static CustomerCatalogService Create(SaigonBiteDbContext db) =>
        new CustomerCatalogService(db, new HubImageResolver(new MinimalWebHostEnvironment { WebRootPath = ResolveWebRoot() }),
            new MenuImageResolver(new MinimalWebHostEnvironment { WebRootPath = ResolveWebRoot() }));

    private static string ResolveWebRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "SaigonBite.Web", "wwwroot");
            if (Directory.Exists(candidate)) return candidate;
            candidate = Path.Combine(dir.FullName, "wwwroot");
            if (Directory.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        return Path.Combine(AppContext.BaseDirectory, "wwwroot");
    }

    private sealed class MinimalWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = string.Empty;
        public IFileProvider WebRootFileProvider { get; set; } = null!;
        public string WebRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; } = string.Empty;
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}