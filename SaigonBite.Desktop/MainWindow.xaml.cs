using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace SaigonBite.Desktop;

public partial class MainWindow : Window
{
    private WebHostLauncher? _launcher;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoadedAsync;
        Closed += OnClosedAsync;
    }

    private async void OnLoadedAsync(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusText.Text = "Starting SaigonBite.Web on this PC…";
            _launcher = await WebHostLauncher.StartAsync();
            StatusText.Text = "Preparing window…";

            var userData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SaigonBite", "WebView2");
            Directory.CreateDirectory(userData);

            await WebView.EnsureCoreWebView2Async(
                await CoreWebView2Environment.CreateAsync(userDataFolder: userData));

            var core = WebView.CoreWebView2!;
            core.Settings.AreDevToolsEnabled = true;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = true;

            core.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                var uri = args.Uri;
                if (IsInAppUri(uri, _launcher.BaseUrl))
                    core.Navigate(uri);
                else
                    Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            };

            core.NavigationCompleted += (_, _) =>
            {
                _ = core.ExecuteScriptAsync("document.documentElement.classList.add('sb-desktop');");
            };

            WebView.Source = new Uri(_launcher.BaseUrl);
            LoadingPanel.Visibility = Visibility.Collapsed;
            WebView.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "SaigonBite could not start",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Application.Current.Shutdown();
        }
    }

    private async void OnClosedAsync(object? sender, EventArgs e)
    {
        if (_launcher is not null)
            await _launcher.DisposeAsync();
    }

    private static bool IsInAppUri(string uri, string baseUrl)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var target))
            return false;
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var origin))
            return false;
        return string.Equals(target.Host, origin.Host, StringComparison.OrdinalIgnoreCase)
               && target.Port == origin.Port;
    }
}