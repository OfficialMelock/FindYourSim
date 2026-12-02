using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using FindYourSim.Models;
using FindYourSim.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace FindYourSim;

public partial class MainWindow : Window
{
    private const string VirtualHost = "https://app.findyoursim.local";

    private readonly RegionRepository _repository = new();
    private readonly UserStateStore _stateStore = new();
    private readonly DeepSearchEngine _deepSearch = new();
    private CancellationTokenSource? _scanCts;
    private string _activeRegionCode = "DE";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;
    private const int WM_NCLBUTTONDOWN = 0xA1;
    private static readonly IntPtr HTCAPTION = new(2);

    public MainWindow()
    {
        InitializeComponent();
        LoadWindowIcon();
        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        StateChanged += OnStateChanged;
        Closed += OnClosed;
    }

    private void LoadWindowIcon()
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream("FindYourSim.Assets.FindYourSim.ico");
            if (stream != null)
            {
                Icon = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            }
        }
        catch { }
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int dark = 1;
        _ = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
        int corner = DWMWCP_ROUND;
        _ = DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            string userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FindYourSim",
                "WebView2");
            Directory.CreateDirectory(userDataFolder);

            var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            await WebView.EnsureCoreWebView2Async(env);

            var core = WebView.CoreWebView2;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;

            core.AddWebResourceRequestedFilter($"{VirtualHost}/*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += OnWebResourceRequested;
            core.WebMessageReceived += OnWebMessageReceived;
            core.NavigationCompleted += (_, _) =>
            {
                WebView.Visibility = Visibility.Visible;
                BootOverlay.Visibility = Visibility.Collapsed;
            };
            core.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                OpenExternalUrl(args.Uri);
            };

            core.Navigate($"{VirtualHost}/index.html");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"FindYourSim konnte die Oberfläche (Edge WebView2) nicht starten:\n{ex.Message}\n\n© 2026 OfficialMelock",
                "FindYourSim — Startfehler",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void OnWebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        try
        {
            var uri = new Uri(e.Request.Uri);
            string path = uri.AbsolutePath.TrimStart('/');
            if (string.IsNullOrEmpty(path)) path = "index.html";

            (string resourceName, string mime) = path.ToLowerInvariant() switch
            {
                "index.html" => ("FindYourSim.WebUI.index.html", "text/html; charset=utf-8"),
                "styles.css" => ("FindYourSim.WebUI.styles.css", "text/css; charset=utf-8"),
                "app.js" => ("FindYourSim.WebUI.app.js", "application/javascript; charset=utf-8"),
                "logo.png" => ("FindYourSim.Assets.FindYourSim_128.png", "image/png"),
                _ => ("", "")
            };

            if (string.IsNullOrEmpty(resourceName))
            {
                e.Response = WebView.CoreWebView2.Environment.CreateWebResourceResponse(null, 404, "Not Found", "");
                return;
            }

            var asm = Assembly.GetExecutingAssembly();
            using var resStream = asm.GetManifestResourceStream(resourceName);
            if (resStream == null)
            {
                e.Response = WebView.CoreWebView2.Environment.CreateWebResourceResponse(null, 404, "Not Found", "");
                return;
            }

            var ms = new MemoryStream();
            resStream.CopyTo(ms);
            ms.Position = 0;

            e.Response = WebView.CoreWebView2.Environment.CreateWebResourceResponse(
                ms, 200, "OK", $"Content-Type: {mime}\r\nCache-Control: no-cache");
        }
        catch
        {
            e.Response = WebView.CoreWebView2.Environment.CreateWebResourceResponse(null, 500, "Server Error", "");
        }
    }

    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var root = doc.RootElement;
            string action = root.TryGetProperty("action", out var a) ? a.GetString() ?? "" : "";

            switch (action)
            {
                case "init":
                    SendInitialState();
                    break;

                case "select_region":
                    if (root.TryGetProperty("regionCode", out var rc) && !string.IsNullOrWhiteSpace(rc.GetString()))
                    {
                        _activeRegionCode = rc.GetString()!;
                        SendRegionData(_activeRegionCode);
                    }
                    break;

                case "update_profile":
                    if (root.TryGetProperty("profile", out var profProp))
                    {
                        string profile = profProp.GetString() ?? "balanced";
                        ScoreWeights? custom = null;
                        if (root.TryGetProperty("customWeights", out var cwProp))
                            custom = JsonSerializer.Deserialize<ScoreWeights>(cwProp.GetRawText(), JsonOpts);

                        _stateStore.State.ScoreProfile = profile;
                        if (custom != null) _stateStore.State.CustomWeights = custom;
                        _stateStore.SaveState(_stateStore.State);

                        var reg = _repository.GetRegion(_activeRegionCode);
                        if (reg != null)
                        {
                            ScoringEngine.EvaluateRegion(reg, profile, custom);
                            SendRegionData(_activeRegionCode);
                        }
                    }
                    break;

                case "save_user_state":
                    if (root.TryGetProperty("userState", out var usProp))
                    {
                        var parsed = JsonSerializer.Deserialize<UserAppState>(usProp.GetRawText(), JsonOpts);
                        if (parsed != null) _stateStore.SaveState(parsed);
                    }
                    break;

                case "start_deep_search":
                    string targetCode = root.TryGetProperty("regionCode", out var sc) && !string.IsNullOrWhiteSpace(sc.GetString())
                        ? sc.GetString()!
                        : _activeRegionCode;
                    _ = StartDeepSearchAsync(targetCode);
                    break;

                case "cancel_deep_search":
                    _scanCts?.Cancel();
                    break;

                case "open_url":
                    if (root.TryGetProperty("url", out var urlProp))
                        OpenExternalUrl(urlProp.GetString());
                    break;

                case "copy_text":
                    if (root.TryGetProperty("text", out var txtProp) && txtProp.GetString() is string clip)
                    {
                        Clipboard.SetText(clip);
                        PostToUi(new { type = "toast", message = "In die Zwischenablage kopiert!" });
                    }
                    break;

                case "export_report":
                    string format = root.TryGetProperty("format", out var fmt) ? fmt.GetString() ?? "csv" : "csv";
                    if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
                        _ = ExportPdfReportAsync();
                    else
                        ExportCurrentRegionReport(format);
                    break;

                case "window_drag":
                    if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
                    ReleaseCapture();
                    SendMessage(new WindowInteropHelper(this).Handle, WM_NCLBUTTONDOWN, HTCAPTION, IntPtr.Zero);
                    break;

                case "window_minimize":
                    WindowState = WindowState.Minimized;
                    break;

                case "window_maximize":
                    WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                    break;

                case "window_close":
                    Close();
                    break;
            }
        }
        catch (Exception ex)
        {
            PostToUi(new { type = "error", message = ex.Message });
        }
    }

    private void SendInitialState()
    {
        var allRegions = _repository.GetAllRegions().Select(r => new
        {
            code = r.Code,
            name = r.Name,
            nativeName = r.NativeName,
            continent = r.Continent,
            currencySymbol = r.CurrencySymbol,
            currencyCode = r.CurrencyCode,
            providerCount = r.Providers.Count,
            planCount = r.Plans.Count
        }).ToList();

        var active = _repository.GetRegion(_activeRegionCode);
        if (active != null)
            ScoringEngine.EvaluateRegion(active, _stateStore.State.ScoreProfile, _stateStore.State.CustomWeights);

        PostToUi(new
        {
            type = "init_state",
            identity = AppIdentity.ToClientPayload(),
            regions = allRegions,
            activeRegion = active,
            userState = _stateStore.State,
            history = _stateStore.History,
            externalRegionsFolder = _repository.ExternalRegionsFolder,
            isMaximized = WindowState == WindowState.Maximized
        });
    }

    private void SendRegionData(string regionCode)
    {
        var region = _repository.GetRegion(regionCode);
        if (region == null) return;
        ScoringEngine.EvaluateRegion(region, _stateStore.State.ScoreProfile, _stateStore.State.CustomWeights);
        PostToUi(new
        {
            type = "region_data",
            activeRegion = region
        });
    }

    private async Task StartDeepSearchAsync(string regionCode)
    {
        _scanCts?.Cancel();
        _scanCts?.Dispose();
        _scanCts = new CancellationTokenSource();
        var ct = _scanCts.Token;

        var region = _repository.GetRegion(regionCode);
        if (region == null) return;

        try
        {
            await _deepSearch.RunDeepSearchAsync(region, _stateStore, update =>
            {
                PostToUi(new
                {
                    type = update.Type,
                    regionCode = update.RegionCode,
                    completed = update.Completed,
                    total = update.Total,
                    provider = update.Provider,
                    updatedPlans = update.UpdatedPlans,
                    feedItems = update.FeedItems,
                    fxRatesFromEur = update.FxRatesFromEur,
                    historyEntry = update.HistoryEntry,
                    diffs = update.Diffs,
                    logLine = update.LogLine,
                    elapsedMs = update.ElapsedMs
                });
            }, ct);
        }
        catch (OperationCanceledException)
        {
            PostToUi(new
            {
                type = "scan_cancelled",
                regionCode,
                logLine = "Live Deep-Search abgebrochen."
            });
        }
    }

    private async Task ExportPdfReportAsync()
    {
        var region = _repository.GetRegion(_activeRegionCode);
        if (region == null || WebView.CoreWebView2 == null) return;

        var dlg = new SaveFileDialog
        {
            Title = $"FindYourSim PDF-Bericht speichern ({region.Name})",
            FileName = $"FindYourSim_Bericht_{region.Code}_{DateTime.Now:yyyy-MM-dd}.pdf",
            Filter = "PDF-Dokument (*.pdf)|*.pdf"
        };

        if (dlg.ShowDialog(this) != true) return;

        try
        {
            // Activate print-report layout briefly in WebView2 and print straight to crisp vector PDF
            await WebView.CoreWebView2.ExecuteScriptAsync("window.__preparePrintMode && window.__preparePrintMode(true);");
            await Task.Delay(120);

            var printSettings = WebView.CoreWebView2.Environment.CreatePrintSettings();
            printSettings.Orientation = CoreWebView2PrintOrientation.Landscape;
            printSettings.ShouldPrintBackgrounds = true;
            printSettings.ShouldPrintHeaderAndFooter = false;
            printSettings.MarginTop = 0.35;
            printSettings.MarginBottom = 0.35;
            printSettings.MarginLeft = 0.35;
            printSettings.MarginRight = 0.35;

            bool ok = await WebView.CoreWebView2.PrintToPdfAsync(dlg.FileName, printSettings);
            await WebView.CoreWebView2.ExecuteScriptAsync("window.__preparePrintMode && window.__preparePrintMode(false);");

            if (ok)
            {
                PostToUi(new { type = "export_done", filePath = dlg.FileName });
            }
            else
            {
                PostToUi(new { type = "error", message = "PDF konnte nicht erstellt werden." });
            }
        }
        catch (Exception ex)
        {
            await WebView.CoreWebView2.ExecuteScriptAsync("window.__preparePrintMode && window.__preparePrintMode(false);");
            PostToUi(new { type = "error", message = $"PDF-Export Fehler: {ex.Message}" });
        }
    }

    private void ExportCurrentRegionReport(string format)
    {
        var region = _repository.GetRegion(_activeRegionCode);
        if (region == null) return;

        bool isJson = string.Equals(format, "json", StringComparison.OrdinalIgnoreCase);
        var dlg = new SaveFileDialog
        {
            Title = $"FindYourSim Bericht exportieren ({region.Name})",
            FileName = $"FindYourSim_{region.Code}_{DateTime.Now:yyyy-MM-dd}.{(isJson ? "json" : "csv")}",
            Filter = isJson ? "JSON-Bericht (*.json)|*.json" : "CSV-Tabelle (*.csv)|*.csv"
        };

        if (dlg.ShowDialog(this) != true) return;

        if (isJson)
        {
            var payload = new
            {
                generatedBy = $"{AppIdentity.AppName} v{AppIdentity.Version}",
                publisher = AppIdentity.Publisher,
                copyright = AppIdentity.CopyrightFull,
                exportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                region = region.Code,
                providerCount = region.Providers.Count,
                plans = region.Plans
            };
            File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            }), Encoding.UTF8);
        }
        else
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# FindYourSim v{AppIdentity.Version} | Publisher: {AppIdentity.Publisher} | {AppIdentity.CopyrightFull}");
            sb.AppendLine("Testsieger;Kategorie;Anbieter;Tarif;Netz;Prioritaet;Datenvolumen;Monatspreis;Effektivpreis;PreisProGB;5G;eSIM;Laufzeit;Smartphone;Score;LiveStatus;OffizielleURL");
            foreach (var p in region.Plans.OrderBy(x => x.Category).ThenByDescending(x => x.Score))
            {
                sb.AppendLine(string.Join(";",
                    p.IsStarWinner ? "★ TESTSIEGER" : "",
                    p.Category,
                    CsvEsc(p.ProviderName),
                    CsvEsc(p.PlanName),
                    CsvEsc(p.NetworkName),
                    CsvEsc(p.NetworkPriority),
                    CsvEsc(p.DataLabel),
                    $"{p.MonthlyPrice:0.00} {region.CurrencySymbol}",
                    $"{p.EffectiveMonthlyCost:0.00} {region.CurrencySymbol}",
                    $"{p.PricePerGb:0.00} {region.CurrencySymbol}",
                    p.Has5G ? "Ja" : "Nein",
                    p.HasESim ? "Ja" : "Nein",
                    CsvEsc(p.ContractLabel),
                    CsvEsc(p.PhoneModel ?? "-"),
                    $"{p.Score:0.0}",
                    p.LiveStatus,
                    p.OfficialUrl));
            }
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
        }

        PostToUi(new { type = "export_done", filePath = dlg.FileName });
    }

    private static string CsvEsc(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private static void OpenExternalUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) return;

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch { }
    }

    private void PostToUi(object payload)
    {
        string json = JsonSerializer.Serialize(payload, JsonOpts);
        Dispatcher.BeginInvoke(() =>
        {
            try { WebView.CoreWebView2?.PostWebMessageAsJson(json); }
            catch { }
        });
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        PostToUi(new { type = "window_state", isMaximized = WindowState == WindowState.Maximized });
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _scanCts?.Cancel();
        _scanCts?.Dispose();
        _deepSearch.Dispose();
    }
}
