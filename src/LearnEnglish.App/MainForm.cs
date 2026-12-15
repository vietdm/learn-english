using System.Runtime.InteropServices;
using System.Text.Json;
using LearnEnglish.Core.Models;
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
    private readonly NotifyIcon _trayIcon;
    private readonly ContextMenuStrip _trayMenu;
    private readonly System.Windows.Forms.Timer _reminderTimer;
    private readonly EventWaitHandle? _showWindowEvent;
    private readonly bool _startMinimized;

    private UserSettings _currentSettings = new();
    private NotificationToastForm? _activeToast;
    private bool _forceExit;
    private bool _hasShownMinimizeTip;
    private bool _allowInitialVisible = true;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public MainForm(ProjectPathGuard guard, bool startMinimized = false, EventWaitHandle? showWindowEvent = null)
    {
        _guard = guard;
        _startMinimized = startMinimized;
        _showWindowEvent = showWindowEvent;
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

        // System Tray Context Menu
        _trayMenu = new ContextMenuStrip();
        var openItem = new ToolStripMenuItem("Mở LearnEnglish")
        {
            Font = new Font(Font, FontStyle.Bold)
        };
        openItem.Click += (_, _) => RestoreFromTray();
        var exitItem = new ToolStripMenuItem("Thoát");
        exitItem.Click += (_, _) => ExitApplication();
        _trayMenu.Items.Add(openItem);
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add(exitItem);

        // System Tray Icon
        _trayIcon = new NotifyIcon
        {
            Text = "LearnEnglish — Từ vựng & IPA",
            Icon = Icon ?? SystemIcons.Application,
            ContextMenuStrip = _trayMenu,
            Visible = true
        };
        _trayIcon.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
            {
                RestoreFromTray();
            }
        };
        _trayIcon.BalloonTipClicked += (_, _) => RestoreFromTray();

        // Periodic study reminder timer
        _reminderTimer = new System.Windows.Forms.Timer();
        _reminderTimer.Tick += (_, _) => ShowStudyReminderNotification();

        LoadSavedSettings();
        if (_startMinimized && _currentSettings.RunInBackground)
        {
            _allowInitialVisible = false;
            ShowInTaskbar = false;
            WindowState = FormWindowState.Minimized;
        }

        Load += OnFormLoad;
        HandleCreated += (_, _) => ApplyTitleBarTheme(IsDarkTheme(_currentSettings.Theme));
        FormClosing += OnFormClosing;

        StartSingleInstanceListener();
    }

    protected override void SetVisibleCore(bool value)
    {
        if (!_allowInitialVisible && value)
        {
            base.SetVisibleCore(false);
            if (!IsHandleCreated)
            {
                CreateHandle();
            }
            return;
        }
        base.SetVisibleCore(value);
    }

    private void StartSingleInstanceListener()
    {
        if (_showWindowEvent is null) return;
        var token = _cts.Token;
        _ = Task.Run(() =>
        {
            var handles = new[] { _showWindowEvent, token.WaitHandle };
            while (!token.IsCancellationRequested)
            {
                int idx = WaitHandle.WaitAny(handles);
                if (idx == 0 && !token.IsCancellationRequested)
                {
                    RestoreFromTray();
                }
                else
                {
                    break;
                }
            }
        }, token);
    }

    private void LoadSavedSettings()
    {
        try
        {
            var stages = new StageRepository(_guard).LoadAll();
            var progress = new ProgressStore(_guard).Load(stages);
            ApplyRuntimeSettings(progress.Settings, syncRegistry: false);
        }
        catch
        {
            ApplyRuntimeSettings(new UserSettings(), syncRegistry: false);
        }
    }

    private void ApplyRuntimeSettings(UserSettings settings, bool syncRegistry)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => ApplyRuntimeSettings(settings, syncRegistry));
            return;
        }

        _currentSettings = settings;
        ApplyTitleBarTheme(IsDarkTheme(settings.Theme));

        if (syncRegistry)
        {
            WindowsStartupHelper.SetEnabled(settings.StartWithWindows);
        }

        _trayIcon.Visible = settings.RunInBackground || settings.NotificationsEnabled;

        _reminderTimer.Stop();
        if (settings.NotificationsEnabled)
        {
            int minutes = Math.Clamp(settings.NotificationIntervalMinutes, 1, 1440);
            _reminderTimer.Interval = minutes * 60_000;
            _reminderTimer.Start();
        }
    }

    private void ShowStudyReminderNotification(bool isTest = false)
    {
        if (IsDisposed || Disposing) return;
        if (InvokeRequired)
        {
            BeginInvoke(() => ShowStudyReminderNotification(isTest));
            return;
        }

        try
        {
            var stages = new StageRepository(_guard).LoadAll();
            var progress = new ProgressStore(_guard).Load(stages);
            var activeStage = stages.FirstOrDefault(s => s.StageNumber == progress.UnlockedStageNumber)
                ?? stages.FirstOrDefault();

            var validLookup = stages
                .SelectMany(s => s.Words.Select(w => (Stage: s, Word: w)))
                .ToDictionary(x => x.Word.Id, x => x, StringComparer.OrdinalIgnoreCase);

            var validWeakIds = progress.WeakWords.Keys.Where(validLookup.ContainsKey).ToList();
            int weakCount = validWeakIds.Count;

            // Pick a spotlight word (50% chance from Weak Words if any exist, otherwise from current stage)
            (StageDocument Stage, VocabEntry Word)? spotlight = null;
            if (validWeakIds.Count > 0 && (activeStage is null || activeStage.Words.Count == 0 || Random.Shared.Next(2) == 0))
            {
                var pickId = validWeakIds[Random.Shared.Next(validWeakIds.Count)];
                spotlight = validLookup[pickId];
            }
            else if (activeStage is not null && activeStage.Words.Count > 0)
            {
                var w = activeStage.Words[Random.Shared.Next(activeStage.Words.Count)];
                spotlight = (activeStage, w);
            }

            ToastNotificationPayload payload;
            var testTag = isTest ? " · Thử nghiệm" : "";
            if (spotlight.HasValue)
            {
                var (st, w) = spotlight.Value;
                var footer = weakCount > 0
                    ? $"Nhắc nhở học bài{testTag} · Hiện còn {weakCount} từ hay quên cần ôn"
                    : $"Nhắc nhở học bài{testTag} · Dành vài phút luyện Smartcard nhé";

                payload = new ToastNotificationPayload(
                    HeaderMeta: $"LearnEnglish · Giai đoạn {st.StageNumber:D2} — {st.Title}",
                    Headline: w.Term,
                    Ipa: w.Ipa,
                    BodyText: w.MeaningVi,
                    ExampleText: string.IsNullOrWhiteSpace(w.ExampleEn) ? null : $"“{w.ExampleEn}”",
                    FooterNote: footer,
                    PrimaryButtonText: "Vào học ngay",
                    IsDark: IsDarkTheme(_currentSettings.Theme),
                    IsVocabSpotlight: true);
            }
            else
            {
                payload = new ToastNotificationPayload(
                    HeaderMeta: $"LearnEnglish · Nhắc nhở học bài{testTag}",
                    Headline: "Đến giờ ôn từ vựng rồi!",
                    Ipa: null,
                    BodyText: "Dành vài phút ôn từ vựng và luyện phát âm tiếng Anh cùng LearnEnglish nhé.",
                    ExampleText: null,
                    FooterNote: null,
                    PrimaryButtonText: "Mở LearnEnglish",
                    IsDark: IsDarkTheme(_currentSettings.Theme),
                    IsVocabSpotlight: false);
            }

            ShowCustomToast(payload);
        }
        catch
        {
            // Never crash on notification display
        }
    }

    private void ShowCustomToast(ToastNotificationPayload payload)
    {
        if (_activeToast is not null && !_activeToast.IsDisposed)
        {
            try { _activeToast.Close(); } catch { }
            _activeToast = null;
        }

        var logoPng = Path.Combine(AppContext.BaseDirectory, "wwwroot", "assets", "app-icon.png");
        if (!File.Exists(logoPng))
        {
            logoPng = _guard.ResolveInsideRoot("src", "LearnEnglish.App", "wwwroot", "assets", "app-icon.png");
        }

        var toast = new NotificationToastForm(payload, RestoreFromTray, logoPng);
        toast.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_activeToast, toast))
            {
                _activeToast = null;
            }
        };
        _activeToast = toast;
        toast.Show();
    }

    private void HideToTray(bool showTip)
    {
        _trayIcon.Visible = true;
        Hide();
        ShowInTaskbar = false;
        if (showTip)
        {
            _hasShownMinimizeTip = true;
            ShowCustomToast(new ToastNotificationPayload(
                HeaderMeta: "LearnEnglish · Đang chạy nền",
                Headline: "Đã thu nhỏ xuống khay hệ thống",
                Ipa: null,
                BodyText: "Nhấn đúp vào icon LearnEnglish ở khay công cụ để mở lại ứng dụng, hoặc click chuột phải để chọn Thoát.",
                ExampleText: null,
                FooterNote: null,
                PrimaryButtonText: "Mở lại ngay",
                IsDark: IsDarkTheme(_currentSettings.Theme),
                IsVocabSpotlight: false));
        }
    }

    private void RestoreFromTray()
    {
        if (IsDisposed || Disposing) return;
        if (InvokeRequired)
        {
            BeginInvoke(RestoreFromTray);
            return;
        }

        _allowInitialVisible = true;
        ShowInTaskbar = true;
        Show();
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }
        BringToFront();
        Activate();
    }

    private void ExitApplication()
    {
        _forceExit = true;
        _reminderTimer.Stop();
        _trayIcon.Visible = false;
        Close();
    }

    private static bool IsDarkTheme(string? theme) =>
        string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase);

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
            ExitApplication();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể khởi tạo giao diện ứng dụng:\n{ex.Message}",
                "LearnEnglish — Lỗi khởi động",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            ExitApplication();
        }
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var requestJson = e.WebMessageAsJson;
            if (requestJson.StartsWith('"'))
            {
                requestJson = JsonSerializer.Deserialize<string>(requestJson) ?? requestJson;
            }

            // Intercept host-only UI actions (e.g. test Windows tray notification)
            using (var reqDoc = JsonDocument.Parse(requestJson))
            {
                var root = reqDoc.RootElement;
                if (root.TryGetProperty("action", out var actEl) &&
                    actEl.ValueKind == JsonValueKind.String &&
                    actEl.GetString() == "ui:testNotification")
                {
                    var reqId = root.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? string.Empty : string.Empty;
                    BeginInvoke(() => ShowStudyReminderNotification(isTest: true));
                    PostJsonToWebView(JsonSerializer.Serialize(new { id = reqId, ok = true, data = new { sent = true } }, JsonOptions));
                    return;
                }
            }

            var responseJson = await _controller.HandleMessageAsync(requestJson, _cts.Token);
            TrySyncHostSettingsFromResponse(requestJson, responseJson);
            PostJsonToWebView(responseJson);
        }
        catch (OperationCanceledException)
        {
            // Closing
        }
        catch (Exception ex)
        {
            var err = JsonSerializer.Serialize(new { id = string.Empty, ok = false, error = ex.Message }, JsonOptions);
            PostJsonToWebView(err);
        }
    }

    private void TrySyncHostSettingsFromResponse(string requestJson, string responseJson)
    {
        try
        {
            bool isSettingsUpdate = requestJson.Contains("\"settings:update\"", StringComparison.Ordinal);
            using var doc = JsonDocument.Parse(responseJson);
            if (!doc.RootElement.TryGetProperty("ok", out var okEl) || !okEl.GetBoolean()) return;
            if (!doc.RootElement.TryGetProperty("data", out var dataEl) || dataEl.ValueKind != JsonValueKind.Object) return;
            if (!dataEl.TryGetProperty("settings", out var settingsEl) || settingsEl.ValueKind != JsonValueKind.Object) return;

            var parsed = JsonSerializer.Deserialize<UserSettings>(settingsEl.GetRawText(), JsonOptions);
            if (parsed is not null)
            {
                ApplyRuntimeSettings(parsed, syncRegistry: isSettingsUpdate);
            }
        }
        catch
        {
            // Ignore parse errors
        }
    }

    private void EmitEventToWebView(string eventName, object payload)
    {
        var json = JsonSerializer.Serialize(new { @event = eventName, data = payload }, JsonOptions);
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
        if (!_forceExit && e.CloseReason == CloseReason.UserClosing && _currentSettings.RunInBackground)
        {
            e.Cancel = true;
            HideToTray(showTip: !_hasShownMinimizeTip);
            return;
        }

        _reminderTimer.Stop();
        _reminderTimer.Dispose();
        if (_activeToast is not null && !_activeToast.IsDisposed)
        {
            try { _activeToast.Close(); } catch { }
            _activeToast = null;
        }
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _trayMenu.Dispose();
        _cts.Cancel();
        _controller.Dispose();
    }
}
