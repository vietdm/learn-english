using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace LearnEnglish.App;

public sealed record ToastNotificationPayload(
    string HeaderMeta,
    string Headline,
    string? Ipa,
    string BodyText,
    string? ExampleText,
    string? FooterNote,
    string PrimaryButtonText,
    bool IsDark,
    bool IsVocabSpotlight);

public sealed class NotificationToastForm : Form
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExTopMost = 0x00000008;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private const int ToastWidth = 468;
    private const int AccentBarWidth = 5;
    private const int PadLeft = 20;
    private const int PadRight = 18;
    private const int PadTop = 14;
    private const int PadBottom = 16;
    private const int AutoCloseMs = 10_000;
    private const int AnimTickMs = 16;

    private readonly ToastNotificationPayload _payload;
    private readonly Action? _onOpenApp;
    private readonly Image? _logoImage;

    private readonly System.Windows.Forms.Timer _animTimer;
    private int _targetX;
    private int _targetY;
    private int _elapsedMs;
    private int _enterTicks;
    private bool _isClosing;
    private bool _isHovered;

    // Interactive hitboxes
    private Rectangle _closeRect;
    private Rectangle _primaryBtnRect;
    private Rectangle _dismissBtnRect;
    private string _hoveredControl = string.Empty;

    // Layout rects computed dynamically so ZERO text is truncated with "..."
    private Rectangle _headerMetaRect;
    private Rectangle _headlineRect;
    private Rectangle _ipaRect;
    private Rectangle _bodyRect;
    private Rectangle _exampleRect;
    private Rectangle _footerRect;

    private readonly Font _fontMeta = new("Segoe UI", 9f, FontStyle.Bold);
    private readonly Font _fontHeadline = new("Segoe UI", 13.5f, FontStyle.Bold);
    private readonly Font _fontIpa = new("Segoe UI", 9.5f, FontStyle.Regular);
    private readonly Font _fontBody = new("Segoe UI", 10f, FontStyle.Regular);
    private readonly Font _fontExample = new("Segoe UI", 9.2f, FontStyle.Italic);
    private readonly Font _fontFooter = new("Segoe UI", 8.5f, FontStyle.Regular);
    private readonly Font _fontBtn = new("Segoe UI", 9.2f, FontStyle.Bold);

    public NotificationToastForm(ToastNotificationPayload payload, Action? onOpenApp, string? logoPngPath)
    {
        _payload = payload;
        _onOpenApp = onOpenApp;

        if (!string.IsNullOrEmpty(logoPngPath) && File.Exists(logoPngPath))
        {
            try
            {
                using var fs = File.OpenRead(logoPngPath);
                _logoImage = Image.FromStream(fs);
            }
            catch
            {
                _logoImage = null;
            }
        }

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

        Width = ToastWidth;
        ComputeDynamicLayout();
        Opacity = 0.0;

        var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
        _targetX = wa.Right - Width - 16;
        _targetY = wa.Bottom - Height - 16;
        Location = new Point(_targetX + 28, _targetY);

        MouseEnter += (_, _) => _isHovered = true;
        MouseLeave += (_, _) =>
        {
            _isHovered = false;
            if (!string.IsNullOrEmpty(_hoveredControl))
            {
                _hoveredControl = string.Empty;
                Cursor = Cursors.Default;
                Invalidate();
            }
        };
        MouseMove += OnToastMouseMove;
        MouseDown += OnToastMouseDown;

        _animTimer = new System.Windows.Forms.Timer { Interval = AnimTickMs };
        _animTimer.Tick += OnAnimTick;
        Load += (_, _) =>
        {
            ApplyRoundedCorners();
            _animTimer.Start();
        };
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WsExNoActivate | WsExToolWindow | WsExTopMost;
            return cp;
        }
    }

    private void ApplyRoundedCorners()
    {
        try
        {
            int pref = DwmwcpRound;
            DwmSetWindowAttribute(Handle, DwmwaWindowCornerPreference, ref pref, sizeof(int));
        }
        catch
        {
            // Ignore on older Windows 10 builds
        }
    }

    private void ComputeDynamicLayout()
    {
        int contentLeft = AccentBarWidth + PadLeft;
        int contentWidth = ToastWidth - contentLeft - PadRight;
        int y = PadTop;

        // Close button top-right
        _closeRect = new Rectangle(ToastWidth - PadRight - 24, PadTop - 2, 24, 24);

        // Header row (logo 22x22 + header text, wrapped cleanly)
        int headerTextX = contentLeft + 30;
        int headerTextW = Math.Max(120, _closeRect.Left - headerTextX - 8);
        var metaSize = MeasureWrapped(_payload.HeaderMeta, _fontMeta, headerTextW);
        int headerHeight = Math.Max(22, metaSize.Height);
        _headerMetaRect = new Rectangle(headerTextX, y + (headerHeight - metaSize.Height) / 2, headerTextW, metaSize.Height);
        y += headerHeight + 10;

        // Headline + optional IPA pill
        if (_payload.IsVocabSpotlight && !string.IsNullOrWhiteSpace(_payload.Ipa))
        {
            var headSize = MeasureWrapped(_payload.Headline, _fontHeadline, contentWidth);
            var ipaSize = TextRenderer.MeasureText(_payload.Ipa, _fontIpa, new Size(contentWidth, 40), TextFormatFlags.NoPadding);
            int ipaPillW = Math.Min(contentWidth, ipaSize.Width + 18);
            int ipaPillH = ipaSize.Height + 6;

            if (headSize.Width + 10 + ipaPillW <= contentWidth && headSize.Height <= 32)
            {
                _headlineRect = new Rectangle(contentLeft, y, headSize.Width + 4, headSize.Height);
                _ipaRect = new Rectangle(_headlineRect.Right + 8, y + Math.Max(0, (headSize.Height - ipaPillH) / 2), ipaPillW, ipaPillH);
                y += Math.Max(headSize.Height, ipaPillH) + 6;
            }
            else
            {
                _headlineRect = new Rectangle(contentLeft, y, contentWidth, headSize.Height);
                y += headSize.Height + 6;
                _ipaRect = new Rectangle(contentLeft, y, ipaPillW, ipaPillH);
                y += ipaPillH + 6;
            }
        }
        else
        {
            var headSize = MeasureWrapped(_payload.Headline, _fontHeadline, contentWidth);
            _headlineRect = new Rectangle(contentLeft, y, contentWidth, headSize.Height);
            _ipaRect = Rectangle.Empty;
            y += headSize.Height + 6;
        }

        // Body text (full Vietnamese meaning or message — NEVER truncated)
        var bodySize = MeasureWrapped(_payload.BodyText, _fontBody, contentWidth);
        _bodyRect = new Rectangle(contentLeft, y, contentWidth, bodySize.Height);
        y += bodySize.Height + 6;

        // Optional example sentence
        if (!string.IsNullOrWhiteSpace(_payload.ExampleText))
        {
            var exSize = MeasureWrapped(_payload.ExampleText, _fontExample, contentWidth);
            _exampleRect = new Rectangle(contentLeft, y, contentWidth, exSize.Height);
            y += exSize.Height + 8;
        }
        else
        {
            _exampleRect = Rectangle.Empty;
        }

        // Optional subtle footer note
        if (!string.IsNullOrWhiteSpace(_payload.FooterNote))
        {
            var footSize = MeasureWrapped(_payload.FooterNote, _fontFooter, contentWidth);
            _footerRect = new Rectangle(contentLeft, y, contentWidth, footSize.Height);
            y += footSize.Height + 10;
        }
        else
        {
            _footerRect = Rectangle.Empty;
            y += 6;
        }

        // Action buttons row
        int btnH = 32;
        var primaryW = Math.Max(118, TextRenderer.MeasureText(_payload.PrimaryButtonText, _fontBtn).Width + 24);
        var dismissW = 86;
        _primaryBtnRect = new Rectangle(contentLeft, y, primaryW, btnH);
        _dismissBtnRect = new Rectangle(_primaryBtnRect.Right + 10, y, dismissW, btnH);
        y += btnH + PadBottom + 4; // +4px for bottom progress bar

        Height = Math.Max(148, y);
    }

    private static Size MeasureWrapped(string text, Font font, int maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return new Size(0, 0);
        return TextRenderer.MeasureText(
            text,
            font,
            new Size(Math.Max(60, maxWidth), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);
    }

    private void OnAnimTick(object? sender, EventArgs e)
    {
        if (IsDisposed) return;

        if (_isClosing)
        {
            var nextOpacity = Opacity - 0.12;
            if (nextOpacity <= 0.02)
            {
                _animTimer.Stop();
                Close();
                return;
            }
            Opacity = nextOpacity;
            return;
        }

        // Smooth ease-out slide-in + fade-in (~220ms)
        if (_enterTicks < 14)
        {
            _enterTicks++;
            double t = _enterTicks / 14.0;
            double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
            Opacity = Math.Min(1.0, eased);
            Location = new Point(_targetX + (int)Math.Round(28 * (1.0 - eased)), _targetY);
            return;
        }

        if (!_isHovered)
        {
            _elapsedMs += AnimTickMs;
            Invalidate(new Rectangle(0, Height - 4, Width, 4));
            if (_elapsedMs >= AutoCloseMs)
            {
                BeginDismiss();
            }
        }
    }

    private void BeginDismiss()
    {
        _isClosing = true;
    }

    private void OnToastMouseMove(object? sender, MouseEventArgs e)
    {
        string hit = string.Empty;
        if (_closeRect.Contains(e.Location)) hit = "close";
        else if (_primaryBtnRect.Contains(e.Location)) hit = "primary";
        else if (_dismissBtnRect.Contains(e.Location)) hit = "dismiss";
        else hit = "card";

        if (hit != _hoveredControl)
        {
            _hoveredControl = hit;
            Cursor = Cursors.Hand;
            Invalidate();
        }
    }

    private void OnToastMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;

        if (_closeRect.Contains(e.Location) || _dismissBtnRect.Contains(e.Location))
        {
            BeginDismiss();
            return;
        }

        // Clicking primary CTA or anywhere else on the card opens LearnEnglish
        _onOpenApp?.Invoke();
        BeginDismiss();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        bool dark = _payload.IsDark;
        Color bg = dark ? Color.FromArgb(0x16, 0x20, 0x33) : Color.FromArgb(0xFF, 0xFF, 0xFF);
        Color border = dark ? Color.FromArgb(0x33, 0x41, 0x55) : Color.FromArgb(0xCB, 0xD5, 0xE1);
        Color accent = dark ? Color.FromArgb(0x2D, 0xD4, 0xBF) : Color.FromArgb(0x0D, 0x94, 0x88);
        Color accentHover = dark ? Color.FromArgb(0x14, 0xB8, 0xA6) : Color.FromArgb(0x0F, 0x76, 0x6E);
        Color onAccent = dark ? Color.FromArgb(0x04, 0x2F, 0x2E) : Color.White;
        Color ipaBg = dark ? Color.FromArgb(0x13, 0x4E, 0x4A) : Color.FromArgb(0xCC, 0xFB, 0xF1);
        Color textPrimary = dark ? Color.FromArgb(0xF1, 0xF5, 0xF9) : Color.FromArgb(0x0F, 0x17, 0x2A);
        Color textSecondary = dark ? Color.FromArgb(0xCB, 0xD5, 0xE1) : Color.FromArgb(0x33, 0x41, 0x55);
        Color textMuted = dark ? Color.FromArgb(0x94, 0xA3, 0xB8) : Color.FromArgb(0x64, 0x74, 0x8B);
        Color subtleBtnBg = dark ? Color.FromArgb(0x24, 0x32, 0x47) : Color.FromArgb(0xF1, 0xF5, 0xF9);
        Color subtleBtnHover = dark ? Color.FromArgb(0x33, 0x41, 0x55) : Color.FromArgb(0xE2, 0xE8, 0xF0);

        // Background + border
        using (var bgBrush = new SolidBrush(bg))
        {
            g.FillRectangle(bgBrush, ClientRectangle);
        }

        // Left teal brand stripe
        using (var stripeBrush = new SolidBrush(accent))
        {
            g.FillRectangle(stripeBrush, 0, 0, AccentBarWidth, Height);
        }

        using (var borderPen = new Pen(border, 1f))
        {
            g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
        }

        // Header logo + meta text
        int contentLeft = AccentBarWidth + PadLeft;
        var logoRect = new Rectangle(contentLeft, PadTop, 22, 22);
        if (_logoImage is not null)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(_logoImage, logoRect);
        }
        else
        {
            using var fallbackBrush = new SolidBrush(accent);
            FillRoundedRect(g, fallbackBrush, logoRect, 5);
        }

        var wrapFlags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(g, _payload.HeaderMeta, _fontMeta, _headerMetaRect, accent, wrapFlags);

        // Close button (X)
        if (_hoveredControl == "close")
        {
            using var hoverBrush = new SolidBrush(subtleBtnHover);
            FillRoundedRect(g, hoverBrush, _closeRect, 6);
        }
        using (var xPen = new Pen(textMuted, 1.8f))
        {
            int cx = _closeRect.X + _closeRect.Width / 2;
            int cy = _closeRect.Y + _closeRect.Height / 2;
            g.DrawLine(xPen, cx - 4, cy - 4, cx + 4, cy + 4);
            g.DrawLine(xPen, cx + 4, cy - 4, cx - 4, cy + 4);
        }

        // Headline
        TextRenderer.DrawText(g, _payload.Headline, _fontHeadline, _headlineRect, textPrimary, wrapFlags);

        // IPA pill
        if (!_ipaRect.IsEmpty && !string.IsNullOrWhiteSpace(_payload.Ipa))
        {
            using var ipaBrush = new SolidBrush(ipaBg);
            FillRoundedRect(g, ipaBrush, _ipaRect, _ipaRect.Height / 2);
            TextRenderer.DrawText(
                g,
                _payload.Ipa,
                _fontIpa,
                _ipaRect,
                accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        // Body
        TextRenderer.DrawText(g, _payload.BodyText, _fontBody, _bodyRect, textSecondary, wrapFlags);

        // Example
        if (!_exampleRect.IsEmpty && !string.IsNullOrWhiteSpace(_payload.ExampleText))
        {
            TextRenderer.DrawText(g, _payload.ExampleText, _fontExample, _exampleRect, textMuted, wrapFlags);
        }

        // Footer note
        if (!_footerRect.IsEmpty && !string.IsNullOrWhiteSpace(_payload.FooterNote))
        {
            TextRenderer.DrawText(g, _payload.FooterNote, _fontFooter, _footerRect, textMuted, wrapFlags);
        }

        // Primary CTA button
        using (var btnBrush = new SolidBrush(_hoveredControl == "primary" ? accentHover : accent))
        {
            FillRoundedRect(g, btnBrush, _primaryBtnRect, 8);
        }
        TextRenderer.DrawText(
            g,
            _payload.PrimaryButtonText,
            _fontBtn,
            _primaryBtnRect,
            onAccent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        // Dismiss button
        using (var secBrush = new SolidBrush(_hoveredControl == "dismiss" ? subtleBtnHover : subtleBtnBg))
        {
            FillRoundedRect(g, secBrush, _dismissBtnRect, 8);
        }
        TextRenderer.DrawText(
            g,
            "Để sau",
            _fontBtn,
            _dismissBtnRect,
            textSecondary,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        // Auto-dismiss progress bar along bottom
        double remainingRatio = Math.Clamp(1.0 - (double)_elapsedMs / AutoCloseMs, 0.0, 1.0);
        int barW = (int)Math.Round((Width - AccentBarWidth) * remainingRatio);
        using (var trackBrush = new SolidBrush(subtleBtnBg))
        {
            g.FillRectangle(trackBrush, AccentBarWidth, Height - 3, Width - AccentBarWidth, 3);
        }
        if (barW > 0)
        {
            using var fillBrush = new SolidBrush(accent);
            g.FillRectangle(fillBrush, AccentBarWidth, Height - 3, barW, 3);
        }
    }

    private static void FillRoundedRect(Graphics g, Brush brush, Rectangle rect, int radius)
    {
        int d = Math.Max(2, radius * 2);
        using var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        g.FillPath(brush, path);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animTimer.Stop();
            _animTimer.Dispose();
            _logoImage?.Dispose();
            _fontMeta.Dispose();
            _fontHeadline.Dispose();
            _fontIpa.Dispose();
            _fontBody.Dispose();
            _fontExample.Dispose();
            _fontFooter.Dispose();
            _fontBtn.Dispose();
        }
        base.Dispose(disposing);
    }
}
