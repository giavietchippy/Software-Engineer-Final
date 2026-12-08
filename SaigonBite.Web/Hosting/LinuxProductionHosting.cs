using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using SaigonBite.Web.Payments;

namespace SaigonBite.Web.Hosting;

/// <summary>
/// Production on Linux: persisted Data Protection keys, reverse-proxy headers, optional startup migrations.
/// </summary>
public static class LinuxProductionHosting
{
    public const string DataProtectionPathEnv = "SAIGONBITE_DATAPROTECTION_PATH";
    public const string ApplyMigrationsEnv = "SAIGONBITE_APPLY_MIGRATIONS";
    public const string DefaultDataProtectionDir = "/var/lib/saigonbite/dataprotection";

    public static void Configure(WebApplicationBuilder builder)
    {
        ConfigureDataProtection(builder);
        ConfigureForwardedHeaders(builder);
    }

    public static void ConfigureDataProtection(WebApplicationBuilder builder)
    {
        var path = Environment.GetEnvironmentVariable(DataProtectionPathEnv);
        if (string.IsNullOrWhiteSpace(path) && builder.Environment.IsProduction() && OperatingSystem.IsLinux())
            path = DefaultDataProtectionDir;

        if (string.IsNullOrWhiteSpace(path))
            return;

        Directory.CreateDirectory(path);
        builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(path))
            .SetApplicationName("SaigonBite");
    }

    public static void ConfigureForwardedHeaders(WebApplicationBuilder builder)
    {
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            if (builder.Environment.IsProduction())
            {
                options.KnownNetworks.Clear();
                options.KnownProxies.Clear();
            }
        });
    }

    public static bool ShouldApplyMigrationsAtStartup(IConfiguration configuration) =>
        IsTruthy(Environment.GetEnvironmentVariable(ApplyMigrationsEnv))
        || configuration.GetValue("Hosting:ApplyMigrationsOnStartup", false);

    public static void WriteStartupBanner(bool isProduction, PaymentGatewayOptions paymentOpts)
    {
        if (!isProduction || !OperatingSystem.IsLinux())
            return;

        Console.WriteLine("── Linux hosting ──");
        Console.WriteLine($"  URLs: {Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "(Kestrel default)"}");
        Console.WriteLine("  Set ConnectionStrings__SaigonBite and SAIGONBITE_SEED_*_PASSWORD before first run.");
        Console.WriteLine("  Guide: docs/LINUX-HOSTING.md");
        if (!string.IsNullOrWhiteSpace(paymentOpts.PublicBaseUrl))
            Console.WriteLine($"  Payments:PublicBaseUrl → {paymentOpts.PublicBaseUrl}");
    }

    private static bool IsTruthy(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && (value.Equals("1", StringComparison.OrdinalIgnoreCase)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("yes", StringComparison.OrdinalIgnoreCase));
}