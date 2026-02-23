using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace CellWatch;

/// <summary>
/// Main application window — dark-themed with embedded WebView2 browser.
/// Runs diagnostics on launch, displays report inline, and provides a
/// "Run Again" toolbar button.
/// </summary>
public sealed class MainForm : Form
{
    private readonly WebView2 _webView;
    private readonly Panel _toolbar;
    private readonly Button _runBtn;
    private readonly Button _exportBtn;
    private readonly Label _statusLabel;
    private string? _lastReportHtml;

    // ── Dark theme colors (match the HTML dashboard) ──
    private static readonly Color BgColor = Color.FromArgb(8, 11, 16);
    private static readonly Color PanelColor = Color.FromArgb(14, 21, 32);
    private static readonly Color BorderColor = Color.FromArgb(26, 42, 58);
    private static readonly Color AccentColor = Color.FromArgb(0, 229, 255);
    private static readonly Color TextColor = Color.FromArgb(200, 216, 232);
    private static readonly Color DimColor = Color.FromArgb(74, 106, 122);

    public MainForm()
    {
        // ── Window setup ──
        Text = "CELL//WATCH — Battery Intelligence System";
        Size = new Size(1200, 850);
        MinimumSize = new Size(800, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgColor;
        ForeColor = TextColor;
        Icon = CreateIcon();

        // ── Toolbar ──
        _toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = PanelColor,
            Padding = new Padding(12, 6, 12, 6),
        };
        _toolbar.Paint += (_, e) =>
        {
            using var pen = new Pen(BorderColor);
            e.Graphics.DrawLine(pen, 0, _toolbar.Height - 1, _toolbar.Width, _toolbar.Height - 1);
        };

        // Logo label
        var logo = new Label
        {
            Text = "CELL//WATCH",
            Font = new Font("Consolas", 12f, FontStyle.Bold),
            ForeColor = AccentColor,
            AutoSize = true,
            Location = new Point(12, 11),
        };

        // Status label
        _statusLabel = new Label
        {
            Text = "Initializing...",
            Font = new Font("Consolas", 9f),
            ForeColor = DimColor,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };

        // Run Again button
        _runBtn = CreateToolButton("⟳ RUN DIAGNOSTICS", 170);
        _runBtn.Click += async (_, _) => await RunDiagnosticsAsync();

        // Export button
        _exportBtn = CreateToolButton("⤓ EXPORT HTML", 140);
        _exportBtn.Click += (_, _) => ExportReport();

        _toolbar.Controls.AddRange([logo, _statusLabel, _runBtn, _exportBtn]);

        // Position buttons on the right
        _toolbar.Resize += (_, _) =>
        {
            _exportBtn.Location = new Point(_toolbar.Width - _exportBtn.Width - 12, 7);
            _runBtn.Location = new Point(_exportBtn.Left - _runBtn.Width - 8, 7);
            _statusLabel.Location = new Point(_runBtn.Left - _statusLabel.Width - 16, 13);
        };

        // ── WebView2 ──
        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = BgColor,
        };

        Controls.Add(_webView);
        Controls.Add(_toolbar);

        // ── Launch ──
        Load += async (_, _) =>
        {
            await InitWebViewAsync();
            await RunDiagnosticsAsync();
        };
    }

    // ═══════════════════════════════════════════════════════
    // WebView2 Initialization
    // ═══════════════════════════════════════════════════════

    private async Task InitWebViewAsync()
    {
        try
        {
            // Use a temp folder for WebView2 user data (no install needed)
            var userDataFolder = Path.Combine(Path.GetTempPath(), "CellWatch_WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            await _webView.EnsureCoreWebView2Async(env);

            // Disable unnecessary features for a cleaner experience
            var settings = _webView.CoreWebView2.Settings;
            settings.AreDefaultContextMenusEnabled = false;
            settings.IsStatusBarEnabled = false;
            settings.AreDevToolsEnabled = false;
            settings.IsZoomControlEnabled = true;

            // Show loading screen
            _webView.CoreWebView2.NavigateToString(LoadingHtml);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"WebView2 runtime is required but could not be initialized.\n\n{ex.Message}\n\n" +
                "Please install the WebView2 Runtime from:\nhttps://developer.microsoft.com/en-us/microsoft-edge/webview2/",
                "CELL//WATCH — Initialization Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }

    // ═══════════════════════════════════════════════════════
    // Run Diagnostics
    // ═══════════════════════════════════════════════════════

    private async Task RunDiagnosticsAsync()
    {
        _runBtn.Enabled = false;
        _exportBtn.Enabled = false;
        _statusLabel.Text = "Running diagnostics...";
        _statusLabel.ForeColor = AccentColor;

        if (_webView.CoreWebView2 != null)
            _webView.CoreWebView2.NavigateToString(LoadingHtml);

        try
        {
            // Run the heavy work on a background thread
            var html = await Task.Run(() =>
            {
                if (!BatteryAnalyzer.HasBattery())
                    throw new InvalidOperationException("No battery detected on this system. This tool requires a laptop with a battery.");

                var tempDir = Path.Combine(Path.GetTempPath(), "CellWatch");
                var (batteryXml, sleepXml) = BatteryAnalyzer.RunDiagnostics(tempDir);
                var data = BatteryAnalyzer.Parse(batteryXml, sleepXml);
                var report = ReportGenerator.GenerateHtml(data);

                // Cleanup temp
                try { Directory.Delete(tempDir, true); } catch { }

                return report;
            });

            _lastReportHtml = html;
            _webView.CoreWebView2!.NavigateToString(html);

            _statusLabel.Text = $"Report generated — {DateTime.Now:HH:mm:ss}";
            _statusLabel.ForeColor = Color.FromArgb(57, 255, 20); // green
            _exportBtn.Enabled = true;
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "Error";
            _statusLabel.ForeColor = Color.FromArgb(255, 34, 68);

            var errorHtml = ErrorHtml(ex.Message);
            if (_webView.CoreWebView2 != null)
                _webView.CoreWebView2.NavigateToString(errorHtml);
        }
        finally
        {
            _runBtn.Enabled = true;
        }
    }

    // ═══════════════════════════════════════════════════════
    // Export
    // ═══════════════════════════════════════════════════════

    private void ExportReport()
    {
        if (string.IsNullOrEmpty(_lastReportHtml)) return;

        using var dlg = new SaveFileDialog
        {
            Title = "Export CELL//WATCH Report",
            Filter = "HTML File|*.html",
            FileName = $"CellWatch-Report-{DateTime.Now:yyyy-MM-dd}.html",
        };

        if (dlg.ShowDialog() == DialogResult.OK)
        {
            File.WriteAllText(dlg.FileName, _lastReportHtml, System.Text.Encoding.UTF8);
            _statusLabel.Text = $"Exported to {Path.GetFileName(dlg.FileName)}";
        }
    }

    // ═══════════════════════════════════════════════════════
    // UI Helpers
    // ═══════════════════════════════════════════════════════

    private static Button CreateToolButton(string text, int width)
    {
        return new Button
        {
            Text = text,
            Width = width,
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Consolas", 8.5f, FontStyle.Bold),
            ForeColor = AccentColor,
            BackColor = PanelColor,
            FlatAppearance =
            {
                BorderColor = BorderColor,
                MouseOverBackColor = Color.FromArgb(20, 35, 50),
                MouseDownBackColor = Color.FromArgb(0, 50, 60),
            },
            Cursor = Cursors.Hand,
        };
    }

    private static Icon CreateIcon()
    {
        // Create a simple 16x16 icon with a battery shape
        using var bmp = new Bitmap(16, 16);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        using var pen = new Pen(AccentColor, 1);
        using var fill = new SolidBrush(AccentColor);
        // Battery body
        g.DrawRectangle(pen, 2, 4, 10, 8);
        // Battery terminal
        g.FillRectangle(fill, 12, 6, 2, 4);
        // Fill level
        g.FillRectangle(fill, 3, 5, 6, 6);
        return Icon.FromHandle(bmp.GetHicon());
    }

    // ═══════════════════════════════════════════════════════
    // Loading & Error HTML
    // ═══════════════════════════════════════════════════════

    private const string LoadingHtml = """
<!DOCTYPE html>
<html><head><meta charset="UTF-8">
<style>
  @import url('https://fonts.googleapis.com/css2?family=Orbitron:wght@400;900&family=Share+Tech+Mono&display=swap');
  * { margin: 0; padding: 0; box-sizing: border-box; }
  body { background: #080b10; color: #c8d8e8; font-family: 'Exo 2', sans-serif; display: flex; align-items: center; justify-content: center; min-height: 100vh; overflow: hidden; }
  body::before { content: ''; position: fixed; inset: 0; background: repeating-linear-gradient(0deg, transparent, transparent 2px, rgba(0,0,0,0.08) 2px, rgba(0,0,0,0.08) 4px); pointer-events: none; z-index: 10; }
  .loader { text-align: center; }
  .logo { font-family: 'Orbitron', monospace; font-weight: 900; font-size: 36px; color: #00e5ff; letter-spacing: 6px; text-shadow: 0 0 20px rgba(0,229,255,0.5); }
  .logo span { color: #ff6b35; }
  .sub { font-family: 'Share Tech Mono', monospace; font-size: 11px; color: #4a6a7a; letter-spacing: 4px; margin-top: 8px; }
  .bar-wrap { margin: 40px auto 0; width: 300px; height: 4px; background: rgba(255,255,255,0.05); border: 1px solid #1a2a3a; overflow: hidden; }
  .bar-fill { height: 100%; width: 30%; background: linear-gradient(90deg, #00e5ff, #39ff14); box-shadow: 0 0 12px rgba(0,229,255,0.6); animation: loading 1.5s ease-in-out infinite; }
  .status { font-family: 'Share Tech Mono', monospace; font-size: 11px; color: #4a6a7a; margin-top: 16px; animation: pulse 2s infinite; }
  @keyframes loading { 0% { margin-left: 0; width: 30%; } 50% { margin-left: 40%; width: 50%; } 100% { margin-left: 70%; width: 30%; } }
  @keyframes pulse { 0%,100% { opacity: 1; } 50% { opacity: 0.4; } }
  .dots { display: inline-flex; gap: 6px; margin-top: 20px; }
  .dot { width: 6px; height: 6px; border-radius: 50%; background: #00e5ff; animation: dotPulse 1.5s ease-in-out infinite; }
  .dot:nth-child(2) { animation-delay: 0.2s; }
  .dot:nth-child(3) { animation-delay: 0.4s; }
  @keyframes dotPulse { 0%,100% { opacity: 0.2; transform: scale(0.8); } 50% { opacity: 1; transform: scale(1.2); } }
</style></head>
<body>
  <div class="loader">
    <div class="logo">CELL<span>//</span>WATCH</div>
    <div class="sub">BATTERY INTELLIGENCE SYSTEM v2.0</div>
    <div class="bar-wrap"><div class="bar-fill"></div></div>
    <div class="status">RUNNING DIAGNOSTICS — PLEASE WAIT</div>
    <div class="dots"><div class="dot"></div><div class="dot"></div><div class="dot"></div></div>
  </div>
</body></html>
""";

    private static string ErrorHtml(string message) => $$"""
<!DOCTYPE html>
<html><head><meta charset="UTF-8">
<style>
  @import url('https://fonts.googleapis.com/css2?family=Orbitron:wght@400;900&family=Share+Tech+Mono&display=swap');
  * { margin: 0; padding: 0; box-sizing: border-box; }
  body { background: #080b10; color: #c8d8e8; font-family: 'Share Tech Mono', monospace; display: flex; align-items: center; justify-content: center; min-height: 100vh; }
  .error-box { text-align: center; max-width: 500px; padding: 40px; border: 1px solid rgba(255,34,68,0.3); background: rgba(255,34,68,0.05); }
  .icon { font-size: 48px; margin-bottom: 16px; }
  h1 { font-family: 'Orbitron', monospace; font-size: 18px; color: #ff2244; letter-spacing: 3px; margin-bottom: 12px; }
  p { font-size: 13px; color: #4a6a7a; line-height: 1.7; }
  .msg { color: #ff6b35; font-size: 12px; margin-top: 16px; padding: 10px; background: rgba(255,107,53,0.08); border-left: 2px solid #ff6b35; text-align: left; }
</style></head>
<body>
  <div class="error-box">
    <div class="icon">⚠</div>
    <h1>DIAGNOSTIC ERROR</h1>
    <p>An error occurred while running battery diagnostics.<br>Make sure you're running as Administrator.</p>
    <div class="msg">{{message}}</div>
  </div>
</body></html>
""";
}
