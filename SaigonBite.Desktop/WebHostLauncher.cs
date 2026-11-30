using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;

namespace SaigonBite.Desktop;

/// <summary>
/// Starts SaigonBite.Web on loopback and tears it down when the desktop shell exits.
/// </summary>
public sealed class WebHostLauncher : IAsyncDisposable
{
    private Process? _process;
    private readonly bool _weStartedServer;

    public string BaseUrl { get; }

    private WebHostLauncher(string baseUrl, bool weStartedServer)
    {
        BaseUrl = baseUrl;
        _weStartedServer = weStartedServer;
    }

    public static async Task<WebHostLauncher> StartAsync(CancellationToken cancellationToken = default)
    {
        const int defaultPort = 5170;
        var defaultUrl = $"http://127.0.0.1:{defaultPort}/";
        if (await IsServerAliveAsync(defaultUrl, cancellationToken).ConfigureAwait(false))
            return new WebHostLauncher(defaultUrl, weStartedServer: false);

        var port = FindFreePort();
        var baseUrl = $"http://127.0.0.1:{port}/";

        var webProject = FindWebProjectPath();
        if (webProject is null)
            throw new InvalidOperationException(
                "Could not find SaigonBite.Web/SaigonBite.Web.csproj. Run the desktop app from the repository folder.");

        var solutionRoot = Path.GetDirectoryName(webProject)!;
        // dotnet run --project needs the repo root (parent of SaigonBite.Web).
        solutionRoot = Path.GetDirectoryName(solutionRoot) ?? solutionRoot;
        var urls = $"http://127.0.0.1:{port}";
        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --project \"{webProject}\" --urls \"{urls}\" --no-launch-profile",
            WorkingDirectory = solutionRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        psi.Environment["DOTNET_ROLL_FORWARD"] = "Major";
        psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        psi.Environment["SAIGONBITE_HOSTED_BY_DESKTOP"] = "1";

        var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start SaigonBite.Web.");
        var launcher = new WebHostLauncher(baseUrl, weStartedServer: true) { _process = process };

        var ready = await launcher.WaitUntilReadyAsync(TimeSpan.FromMinutes(2), cancellationToken).ConfigureAwait(false);
        if (!ready)
        {
            await launcher.DisposeAsync().ConfigureAwait(false);
            throw new TimeoutException("SaigonBite.Web did not start in time. Check SQL Server LocalDB and dotnet restore.");
        }

        return launcher;
    }

    public async ValueTask DisposeAsync()
    {
        if (!_weStartedServer || _process is null)
            return;

        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                await _process.WaitForExitAsync().ConfigureAwait(false);
            }
        }
        catch
        {
            // Best effort on shutdown.
        }
        finally
        {
            _process.Dispose();
            _process = null;
        }
    }

    private async Task<bool> WaitUntilReadyAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_process is { HasExited: true })
                return false;
            if (await IsServerAliveAsync(BaseUrl, cancellationToken).ConfigureAwait(false))
                return true;
            await Task.Delay(400, cancellationToken).ConfigureAwait(false);
        }

        return false;
    }

    private static async Task<bool> IsServerAliveAsync(string baseUrl, CancellationToken cancellationToken)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            using var response = await client.GetAsync(baseUrl, cancellationToken).ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private static int FindFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string? FindWebProjectPath()
  {
    // Published layout: Web folder next to the desktop exe.
    var baseDir = AppContext.BaseDirectory;
    var sibling = Path.Combine(baseDir, "Web", "SaigonBite.Web.csproj");
    if (File.Exists(sibling))
      return Path.GetFullPath(sibling);

    var siblingDll = Path.Combine(baseDir, "Web", "SaigonBite.Web.dll");
    if (File.Exists(siblingDll))
      return null; // caller could extend to run dll — dev uses csproj walk.

    var dir = new DirectoryInfo(baseDir);
    while (dir is not null)
    {
      var candidate = Path.Combine(dir.FullName, "SaigonBite.Web", "SaigonBite.Web.csproj");
      if (File.Exists(candidate))
        return candidate;
      dir = dir.Parent;
    }

    return null;
  }
}