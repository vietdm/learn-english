using System.Text.Json;
using LearnEnglish.Core.Services;
using LearnEnglish.Core.Storage;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace LearnEnglish.App;

public sealed class MainForm : Form
{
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
        FormClosing += OnFormClosing;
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

            // Also intercept https://app.local/audio/* -> local file inside <ProjectRoot>/data/audio/
            // so the unified URL contract https://app.local/audio/<voice>/<hash>.mp3 resolves cleanly.
            core.AddWebResourceRequestedFilter("https://app.local/audio/*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += OnAudioWebResourceRequested;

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

    private void OnAudioWebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        try
        {
            var uri = new Uri(e.Request.Uri);
            var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            // Expect: ["audio", "<voiceId>", "<hash>.mp3"]
            if (segments.Length != 3 || !segments[0].Equals("audio", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var safeVoice = AudioHash.ValidateVoiceId(segments[1]);
            var fileName = Path.GetFileName(segments[2]);
            if (!fileName.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var filePath = _guard.ResolveInsideRoot("data", "audio", safeVoice, fileName);
            if (!File.Exists(filePath))
            {
                e.Response = _webView.CoreWebView2.Environment.CreateWebResourceResponse(
                    null, 404, "Not Found", "Content-Type: text/plain");
                return;
            }

            var bytes = File.ReadAllBytes(filePath);
            var stream = new MemoryStream(bytes);
            e.Response = _webView.CoreWebView2.Environment.CreateWebResourceResponse(
                stream,
                200,
                "OK",
                $"Content-Type: audio/mpeg\r\nContent-Length: {bytes.Length}\r\nAccept-Ranges: bytes\r\nCache-Control: public, max-age=31536000");
        }
        catch
        {
            e.Response = _webView.CoreWebView2.Environment.CreateWebResourceResponse(
                null, 403, "Forbidden", "Content-Type: text/plain");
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
