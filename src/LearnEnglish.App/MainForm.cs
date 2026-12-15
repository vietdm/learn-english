using System.Runtime.InteropServices;
using System.Text.Json;
using LearnEnglish.Core.Services;
using LearnEnglish.Core.Storage;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace LearnEnglish.App;

public sealed class MainForm : Form
{
    private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private readonly ProjectPathGuard _guard;
    private readonly AppController _controller;
    private readonly WebView2 _webView;
    private readonly CancellationTokenSource _cts = new();

    private static readonly JsonSerializerOptions EventJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public MainForm(ProjectPathGuard guard)
    {
        _guard = guard;
        _controller = new AppController(guard, new EdgeTtsClient(), EmitEventToWebView);

        Text = "LearnEnglish — Từ vựng & IPA";
        Width = 1280;
        Height = 820;
        MinimumSize = new Size(960, 640);
        StartPosition = FormStartPosition.CenterScreen;
        TryApplyAppIcon();

        _webView = new WebView2
        {
            Dock = DockStyle.Fill
        };
        Controls.Add(_webView);

        Load += OnFormLoad;
        HandleCreated += (_, _) => ApplySavedThemeToTitleBar();
        FormClosing += OnFormClosing;
    }

    private void ApplySavedThemeToTitleBar()
    {
        try
        {
            var stages = new StageRepository(_guard).LoadAll();
            var progress = new ProgressStore(_guard).Load(stages);
            ApplyTitleBarTheme(string.Equals(progress.Settings.Theme, "dark", StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            ApplyTitleBarTheme(false);
        }
    }

    private void ApplyTitleBarTheme(bool isDark)
    {
        if (IsDisposed || Disposing) return;
        if (InvokeRequired)
        {
            BeginInvoke(() => ApplyTitleBarTheme(isDark));
            return;
        }

        BackColor = isDark ? Color.FromArgb(0x0F, 0x17, 0x2A) : Color.FromArgb(0xF8, 0xFA, 0xFC);

        if (!IsHandleCreated) return;
        try
        {
            int darkVal = isDark ? 1 : 0;
            if (DwmSetWindowAttribute(Handle, DwmwaUseImmersiveDarkMode, ref darkVal, sizeof(int)) != 0)
            {
                DwmSetWindowAttribute(Handle, DwmwaUseImmersiveDarkModeBefore20H1, ref darkVal, sizeof(int));
            }

            // Windows 11 custom caption & text color (COLORREF 0x00BBGGRR)
            int captionColor = isDark ? 0x0024130B : 0x00FFFFFF; // #0B1324 dark / #FFFFFF light
            int textColor = isDark ? 0x00F9F5F1 : 0x002A170F;    // #F1F5F9 dark / #0F172A light
            DwmSetWindowAttribute(Handle, DwmwaCaptionColor, ref captionColor, sizeof(int));
            DwmSetWindowAttribute(Handle, DwmwaTextColor, ref textColor, sizeof(int));
        }
        catch
        {
            // Ignore on Windows versions that don't support these DWM attributes
        }
    }

    private async void OnFormLoad(object? sender, EventArgs e)
    {
        try
        {
            var userDataFolder = _guard.ResolveInsideRoot("data", "webview2");
            Directory.CreateDirectory(userDataFolder);

            var audioFolder = _guard.ResolveInsideRoot("data", "audio");
            Directory.CreateDirectory(audioFolder);

            var wwwrootFolder = Path.Combine(AppContext.BaseDirectory, "wwwroot");
            if (!Directory.Exists(wwwrootFolder))
            {
                wwwrootFolder = _guard.ResolveInsideRoot("src", "LearnEnglish.App", "wwwroot");
            }

            var env = await CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: userDataFolder);

            await _webView.EnsureCoreWebView2Async(env);

            var core = _webView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDevToolsEnabled = true;

            core.SetVirtualHostNameToFolderMapping(
                "app.local",
                wwwrootFolder,
                CoreWebView2HostResourceAccessKind.Allow);

            core.SetVirtualHostNameToFolderMapping(
                "audio.app.local",
                audioFolder,
                CoreWebView2HostResourceAccessKind.Allow);

            core.NavigationStarting += (_, args) =>
            {
                if (!args.Uri.StartsWith("https://app.local/", StringComparison.OrdinalIgnoreCase))
                {
                    args.Cancel = true;
                }
            };

            core.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
            };

            core.WebMessageReceived += OnWebMessageReceived;
            core.Navigate("https://app.local/index.html");
        }
        catch (WebView2RuntimeNotFoundException)
        {
            MessageBox.Show(
                "Không tìm thấy Microsoft Edge WebView2 Runtime trên máy.\nVui lòng cài đặt Edge WebView2 Runtime từ Microsoft để mở ứng dụng.",
                "LearnEnglish — Thiếu WebView2 Runtime",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể khởi tạo giao diện ứng dụng:\n{ex.Message}",
                "LearnEnglish — Lỗi khởi động",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            Close();
        }
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var requestJson = e.WebMessageAsJson;
            // If JS passed a string via postMessage(JSON.stringify(...)), unwrap it
            if (requestJson.StartsWith('"'))
            {
                requestJson = JsonSerializer.Deserialize<string>(requestJson) ?? requestJson;
            }

            var responseJson = await _controller.HandleMessageAsync(requestJson, _cts.Token);
            TrySyncTitleBarThemeFromResponse(responseJson);
            PostJsonToWebView(responseJson);
        }
        catch (OperationCanceledException)
        {
            // Closing
        }
        catch (Exception ex)
        {
            var err = JsonSerializer.Serialize(new { id = string.Empty, ok = false, error = ex.Message }, EventJsonOptions);
            PostJsonToWebView(err);
        }
    }

    private void TrySyncTitleBarThemeFromResponse(string responseJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseJson);
            if (!doc.RootElement.TryGetProperty("ok", out var okEl) || !okEl.GetBoolean()) return;
            if (!doc.RootElement.TryGetProperty("data", out var dataEl) || dataEl.ValueKind != JsonValueKind.Object) return;
            if (!dataEl.TryGetProperty("settings", out var settingsEl) || settingsEl.ValueKind != JsonValueKind.Object) return;
            if (settingsEl.TryGetProperty("theme", out var themeEl) && themeEl.ValueKind == JsonValueKind.String)
            {
                ApplyTitleBarTheme(string.Equals(themeEl.GetString(), "dark", StringComparison.OrdinalIgnoreCase));
            }
        }
        catch
        {
            // Ignore parse errors
        }
    }

    private void EmitEventToWebView(string eventName, object payload)
    {
        var json = JsonSerializer.Serialize(new { @event = eventName, data = payload }, EventJsonOptions);
        PostJsonToWebView(json);
    }

    private void PostJsonToWebView(string json)
    {
        if (IsDisposed || Disposing) return;
        try
        {
            if (InvokeRequired)
            {
                BeginInvoke(() => PostJsonToWebView(json));
                return;
            }

            if (_webView.CoreWebView2 is not null)
            {
                _webView.CoreWebView2.PostWebMessageAsJson(json);
            }
        }
        catch
        {
            // Ignore messages during shutdown
        }
    }

    private void TryApplyAppIcon()
    {
        try
        {
            var icoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (File.Exists(icoPath))
            {
                Icon = new Icon(icoPath);
                return;
            }
            var exePath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
            {
                Icon = Icon.ExtractAssociatedIcon(exePath);
            }
        }
        catch
        {
            // Keep default icon if unavailable
        }
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        _cts.Cancel();
        _controller.Dispose();
    }
}
