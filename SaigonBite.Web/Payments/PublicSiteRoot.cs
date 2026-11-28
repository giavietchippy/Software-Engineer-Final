using Microsoft.Extensions.Options;

namespace SaigonBite.Web.Payments;

/// <summary>
/// Public base URL for payment return links. Uses the request host when browsing via an HTTPS tunnel.
/// </summary>
public sealed class PublicSiteRoot
{
    private readonly IHttpContextAccessor _http;
    private readonly PaymentGatewayOptions _options;

    public PublicSiteRoot(IHttpContextAccessor http, IOptions<PaymentGatewayOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public string GetBaseUrl()
    {
        var request = _http.HttpContext?.Request;
        if (request is not null && TryGetTunnelRoot(request, out var root))
            return root;
        return _options.PublicBaseUrl.TrimEnd('/');
    }

    internal static bool IsTunnelOrPublicDevHost(string host) =>
        host.EndsWith(".trycloudflare.com", StringComparison.OrdinalIgnoreCase)
        || host.EndsWith(".devtunnels.ms", StringComparison.OrdinalIgnoreCase)
        || host.Contains("ngrok", StringComparison.OrdinalIgnoreCase);

    private static bool TryGetTunnelRoot(HttpRequest request, out string root)
    {
        root = "";
        var host = request.Host.Host;
        if (string.IsNullOrEmpty(host)) return false;
        if (!IsTunnelOrPublicDevHost(host)) return false;
        root = $"https://{request.Host}";
        return true;
    }
}