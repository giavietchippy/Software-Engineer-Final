using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using SaigonBite.Web.Payments;

namespace SaigonBite.Web.Hosting;

/// <summary>
/// Dev/LAN: listen on Wi‑Fi, set payment return URLs to a phone-reachable host, skip HTTPS redirect on HTTP.
/// </summary>
public static class LanHosting
{
    public const string LanEnvVar = "SAIGONBITE_LAN";
    public const string AutoBaseUrlEnvVar = "SAIGONBITE_LAN_AUTO_BASE_URL";
    public const string PublicBaseUrlEnvVar = "SAIGONBITE_PUBLIC_BASE_URL";

    public static bool IsEnabled(IConfiguration configuration) =>
        configuration.GetValue("LanHosting:Enabled", false)
        || IsTruthy(Environment.GetEnvironmentVariable(LanEnvVar))
        || IsTruthy(Environment.GetEnvironmentVariable(AutoBaseUrlEnvVar));

    public static bool ShouldAutoPublicBaseUrl(IConfiguration configuration) =>
        configuration.GetValue("LanHosting:AutoPublicBaseUrl", false)
        || IsTruthy(Environment.GetEnvironmentVariable(AutoBaseUrlEnvVar));

    public static string? GetPreferredLanIPv4()
    {
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up) continue;
            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                continue;

            var props = nic.GetIPProperties();
            if (props.GatewayAddresses.Count == 0) continue;

            foreach (var uni in props.UnicastAddresses)
            {
                if (uni.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                var ip = uni.Address;
                if (IPAddress.IsLoopback(ip)) continue;
                var b = ip.GetAddressBytes();
                if (b[0] == 169 && b[1] == 254) continue;
                return ip.ToString();
            }
        }

        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up) continue;
            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                continue;

            foreach (var uni in nic.GetIPProperties().UnicastAddresses)
            {
                if (uni.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                var ip = uni.Address;
                if (IPAddress.IsLoopback(ip)) continue;
                var b = ip.GetAddressBytes();
                if (b[0] == 169 && b[1] == 254) continue;
                return ip.ToString();
            }
        }

        return null;
    }

    public static int ResolveHttpPort(IConfiguration configuration)
    {
        var urls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS")
            ?? configuration["ASPNETCORE_URLS"];

        if (!string.IsNullOrWhiteSpace(urls))
        {
            foreach (var part in urls.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!part.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) continue;
                if (!Uri.TryCreate(part, UriKind.Absolute, out var uri)) continue;
                return uri.Port;
            }
        }

        return configuration.GetValue("LanHosting:HttpPort", 5170);
    }

    public static string BuildHttpLanUrl(IConfiguration configuration)
    {
        var ip = GetPreferredLanIPv4();
        if (ip is null) return string.Empty;
        var port = ResolveHttpPort(configuration);
        return $"http://{ip}:{port}";
    }

    public static void WriteStartupBanner(bool isDevelopment, IConfiguration configuration, PaymentGatewayOptions payments)
    {
        if (!isDevelopment) return;

        var lan = IsEnabled(configuration);
        if (!lan) return;

        var lanUrl = BuildHttpLanUrl(configuration);
        Console.WriteLine("── LAN (phones on same Wi‑Fi) ──");
        if (string.IsNullOrEmpty(lanUrl))
            Console.WriteLine("  Could not detect a LAN IPv4. Set SAIGONBITE_PUBLIC_BASE_URL manually.");
        else
        {
            Console.WriteLine($"  Open on phone: {lanUrl}");
            Console.WriteLine("  Use HTTP on the phone (dev cert HTTPS is not trusted on mobiles).");
        }

        Console.WriteLine($"  Payments PublicBaseUrl: {payments.PublicBaseUrl}");
        if (payments.Mode.Equals("Live", StringComparison.OrdinalIgnoreCase)
            && payments.PublicBaseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            Console.WriteLine("  Live pay: some providers need public HTTPS — use ngrok or set SAIGONBITE_PUBLIC_BASE_URL.");
        Console.WriteLine("  If the phone cannot connect, allow firewall: scripts\\open-lan-firewall.cmd");
    }

    private static bool IsTruthy(string? value) =>
        string.Equals(value, "1", StringComparison.OrdinalIgnoreCase)
        || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
        || string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase);
}

public sealed class LanPublicBaseUrlPostConfigure : IPostConfigureOptions<PaymentGatewayOptions>
{
    private readonly IConfiguration _configuration;

    public LanPublicBaseUrlPostConfigure(IConfiguration configuration) =>
        _configuration = configuration;

    public void PostConfigure(string? name, PaymentGatewayOptions options)
    {
        var explicitUrl = Environment.GetEnvironmentVariable(LanHosting.PublicBaseUrlEnvVar);
        if (!string.IsNullOrWhiteSpace(explicitUrl))
        {
            options.PublicBaseUrl = explicitUrl.Trim().TrimEnd('/');
            return;
        }

        var fromConfig = _configuration["LanHosting:PublicBaseUrl"];
        if (!string.IsNullOrWhiteSpace(fromConfig))
        {
            options.PublicBaseUrl = fromConfig.Trim().TrimEnd('/');
            return;
        }

        if (!LanHosting.ShouldAutoPublicBaseUrl(_configuration)) return;

        var lan = LanHosting.BuildHttpLanUrl(_configuration);
        if (!string.IsNullOrEmpty(lan))
            options.PublicBaseUrl = lan;
    }
}