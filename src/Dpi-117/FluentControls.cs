using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Dpi117;

public static class FluentColors
{
    public static AppTheme Current { get; private set; } = ThemeManager.FluentDark;

    public static void Apply(AppTheme theme)
    {
        Current = theme ?? ThemeManager.FluentDark;
    }

    public static Color CanvasBg => Current.CanvasTop;
    public static Color CanvasBottom => Current.CanvasBottom;
    public static Color CardBg => Current.CardBg;
    public static Color CardBgBottom => Current.CardBgBottom;
    public static Color CardBorder => Current.CardBorder;
    public static Color CardTopHighlight => Current.CardTopHighlight;

    public static Color ControlFill => Current.ControlFill;
    public static Color ControlHover => Current.ControlHover;
    public static Color ControlPressed => Current.ControlPressed;
    public static Color ControlBorder => Current.ControlBorder;
    public static Color Divider => Current.Divider;

    public static Color AccentBlue => Current.Accent;
    public static Color AccentBlueHover => Current.AccentHover;
    public static Color AccentBluePressed => Current.AccentPressed;
    public static Color AccentTextDark => Current.AccentText;

    public static Color SuccessGreen => Current.Success;
    public static Color DangerRed => Current.Danger;
    public static Color DangerRedHover => Current.DangerHover;
    public static Color DangerRedPressed => Current.DangerPressed;
    public static Color SoftRedText => Current.SoftDangerText;
    public static Color WarningAmber => Current.Warning;
    public static Color ScanPurple => Current.Scan;

    public static Color TextPrimary => Current.TextPrimary;
    public static Color TextSecondary => Current.TextSecondary;
    public static Color TextMuted => Current.TextMuted;
    public static Color LogBg => Current.LogBg;
}

public static class FluentWindowHelper
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwcpRound = 2;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? pszSubAppName, string? pszSubIdList);

    public static void ApplyThemeChrome(IntPtr hwnd, AppTheme theme)
    {
        if (hwnd == IntPtr.Zero)
            return;

        try
        {
            int dark = theme.IsLight ? 0 : 1;
            DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));

            int round = DwmwcpRound;
            DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref round, sizeof(int));

            int borderColor = ToColorRef(theme.CardBorder);
            DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref borderColor, sizeof(int));

            int captionColor = ToColorRef(theme.CanvasTop);
            DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref captionColor, sizeof(int));
        }
        catch
        {
        }
    }

    public static void ApplyScrollBarTheme(IntPtr hwnd, bool isLight)
    {
        if (hwnd == IntPtr.Zero)
            return;

        try
        {
            SetWindowTheme(hwnd, isLight ? "Explorer" : "DarkMode_Explorer", null);
        }
        catch
        {
        }
    }

    private static int ToColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);
}

public static class FluentBackgroundPainter
{
    public static void PaintCanvas(Graphics g, Rectangle bounds)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        AppTheme theme = FluentColors.Current;
        if (theme.CanvasTop == theme.CanvasBottom && theme.Style == ThemeVisualStyle.Fluent)
        {
            using var solid = new SolidBrush(theme.CanvasTop);
            g.FillRectangle(solid, bounds);
            return;
        }

        using var grad = new LinearGradientBrush(bounds, theme.CanvasTop, theme.CanvasBottom, LinearGradientMode.Vertical);
        g.FillRectangle(grad, bounds);

        if (theme.Style == ThemeVisualStyle.FrutigerAero)
        {
            using var path = new GraphicsPath();
            path.AddEllipse(-80, -90, 380, 260);
            using var pgb = new PathGradientBrush(path)
            {
                CenterColor = Color.FromArgb(120, 255, 255, 255),
                SurroundColors = [Color.FromArgb(0, 255, 255, 255)]
            };
            g.FillPath(pgb, path);
        }
        else if (theme.Style == ThemeVisualStyle.Vaporwave)
        {
            using var gridPen = new Pen(Color.FromArgb(32, 0, 245, 212), 1f);
            int horizon = bounds.Height / 2;
            for (int y = horizon; y < bounds.Height; y += 22)
            {
                g.DrawLine(gridPen, 0, y, bounds.Width, y);
            }

            int cx = bounds.Width / 2;
            for (int offset = -400; offset <= 400; offset += 65)
            {
                g.DrawLine(gridPen, cx + offset / 4, horizon, cx + offset, bounds.Height);
            }

            using var horizonGlow = new Pen(Color.FromArgb(75, 255, 79, 216), 1.5f);
            g.DrawLine(horizonGlow, 0, horizon, bounds.Width, horizon);
        }
    }

    public static void PaintParentCanvasForChild(Control child, Graphics g)
    {
        int ox = 0;
        int oy = 0;
        Control? cur = child;
        while (cur != null && cur is not Form)
        {
            ox += cur.Left;
            oy += cur.Top;
            cur = cur.Parent;
        }

        Size rootSize = cur?.ClientSize ?? child.Size;
        if (rootSize.Width <= 0 || rootSize.Height <= 0)
            rootSize = new Size(520, 600);

        GraphicsState state = g.Save();
        g.TranslateTransform(-ox, -oy);
        PaintCanvas(g, new Rectangle(0, 0, rootSize.Width, rootSize.Height));
        g.Restore(state);
    }
}

public static class FluentGraphics
{
    public static GraphicsPath CreateRoundedRectPath(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return path;

        int r = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2);
        if (r <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        int d = r * 2;
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Font TryCreateFont(string preferredFamily, float size, FontStyle style = FontStyle.Regular)
    {
        try
        {
            using var probe = new FontFamily(preferredFamily);
            if (probe.IsStyleAvailable(style))
                return new Font(probe, size, style);
        }
        catch
        {
        }
        return new Font("Segoe UI", size, style);
    }
}

public enum FluentVisualState
{
    Stopped,
    Running,
    Scanning
}

public enum FluentButtonKind
{
    Accent,
    Danger,
    Secondary,
    Subtle
}

public sealed class FluentCanvasPanel : Panel
{
    public FluentCanvasPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        FluentBackgroundPainter.PaintParentCanvasForChild(this, e.Graphics);
    }
}

public sealed class FluentCard : Panel
{
    public int CornerRadius { get; set; } = 8;

    public FluentCard()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);
        BackColor = FluentColors.CardBg;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        FluentBackgroundPainter.PaintParentCanvasForChild(this, e.Graphics);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width <= 2 || rect.Height <= 2)
            return;

        AppTheme theme = FluentColors.Current;
        using GraphicsPath path = FluentGraphics.CreateRoundedRectPath(rect, CornerRadius);

        if (theme.CardBg != theme.CardBgBottom)
        {
            using var grad = new LinearGradientBrush(rect, theme.CardBg, theme.CardBgBottom, LinearGradientMode.Vertical);
            e.Graphics.FillPath(grad, path);
        }
        else
        {
            using var fill = new SolidBrush(theme.CardBg);
            e.Graphics.FillPath(fill, path);
        }

        if (theme.Style == ThemeVisualStyle.FrutigerAero)
        {
            Region prev = e.Graphics.Clip;
            e.Graphics.SetClip(path);
            var glossRect = new Rectangle(0, 0, Width, Math.Max(18, Height / 3));
            using var gloss = new LinearGradientBrush(
                glossRect,
                Color.FromArgb(125, 255, 255, 255),
                Color.FromArgb(10, 255, 255, 255),
                LinearGradientMode.Vertical);
            e.Graphics.FillRectangle(gloss, glossRect);
            e.Graphics.Clip = prev;
        }

        using var border = new Pen(theme.CardBorder, 1f);
        e.Graphics.DrawPath(border, path);

        using var highlight = new Pen(theme.CardTopHighlight, 1f);
        int inset = Math.Min(CornerRadius, Width / 3);
        if (Width - inset * 2 > 4)
            e.Graphics.DrawLine(highlight, inset, 1, Width - 1 - inset, 1);
    }
}

public sealed class FluentButton : Control
{
    private FluentButtonKind _kind = FluentButtonKind.Secondary;
    private bool _hovered;
    private bool _pressed;

    public FluentButtonKind Kind
    {
        get => _kind;
        set { _kind = value; Invalidate(); }
    }

    public int CornerRadius { get; set; } = 6;

    public FluentButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor
            | ControlStyles.Selectable,
            true);
        Cursor = Cursors.Hand;
        Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9.5f, FontStyle.Bold);
        Size = new Size(120, 34);
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); _hovered = false; _pressed = false; Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); if (Enabled) { _hovered = true; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; _pressed = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (Enabled && e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space))
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Parent is FluentCard)
        {
            using var clearBrush = new SolidBrush(FluentColors.CardBgBottom == FluentColors.CardBg ? FluentColors.CardBg : Parent.BackColor);
            e.Graphics.FillRectangle(clearBrush, ClientRectangle);
        }
        else
        {
            FluentBackgroundPainter.PaintParentCanvasForChild(this, e.Graphics);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width <= 2 || rect.Height <= 2)
            return;

        AppTheme theme = FluentColors.Current;
        Color bg;
        Color fg;
        Color borderCol;
        bool drawBorder = true;

        if (!Enabled)
        {
            bg = theme.IsLight ? Color.FromArgb(228, 228, 228) : Color.FromArgb(48, 48, 48);
            fg = theme.TextMuted;
            borderCol = theme.CardBorder;
        }
        else if (_kind == FluentButtonKind.Accent)
        {
            bg = _pressed ? theme.AccentPressed : (_hovered ? theme.AccentHover : theme.Accent);
            fg = theme.AccentText;
            borderCol = ControlPaint.Light(theme.Accent, 0.25f);
        }
        else if (_kind == FluentButtonKind.Danger)
        {
            bg = _pressed ? theme.DangerPressed : (_hovered ? theme.DangerHover : theme.Danger);
            fg = Color.White;
            borderCol = ControlPaint.Light(theme.Danger, 0.25f);
        }
        else if (_kind == FluentButtonKind.Subtle)
        {
            bg = _pressed ? theme.ControlPressed : (_hovered ? theme.ControlFill : Color.Transparent);
            fg = theme.Accent;
            borderCol = Color.Transparent;
            drawBorder = _hovered || _pressed;
            if (drawBorder) borderCol = theme.ControlBorder;
        }
        else
        {
            bg = _pressed ? theme.ControlPressed : (_hovered ? theme.ControlHover : theme.ControlFill);
            fg = theme.TextPrimary;
            borderCol = theme.ControlBorder;
        }

        using GraphicsPath path = FluentGraphics.CreateRoundedRectPath(rect, CornerRadius);
        if (bg != Color.Transparent)
        {
            using var fill = new SolidBrush(bg);
            e.Graphics.FillPath(fill, path);

            if (theme.Style == ThemeVisualStyle.FrutigerAero && Enabled)
            {
                Region prev = e.Graphics.Clip;
                e.Graphics.SetClip(path);
                var gelRect = new Rectangle(0, 0, Width, Math.Max(10, Height / 2));
                using var gel = new LinearGradientBrush(
                    gelRect,
                    Color.FromArgb(115, 255, 255, 255),
                    Color.FromArgb(15, 255, 255, 255),
                    LinearGradientMode.Vertical);
                e.Graphics.FillRectangle(gel, gelRect);
                e.Graphics.Clip = prev;
            }
        }

        if (drawBorder && borderCol != Color.Transparent)
        {
            using var border = new Pen(borderCol, 1f);
            e.Graphics.DrawPath(border, path);
        }

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            ClientRectangle,
            fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

public sealed class FluentToggleSwitch : Control
{
    private bool _checked;
    private bool _hovered;

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? CheckedChanged;

    public FluentToggleSwitch()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor
            | ControlStyles.Selectable,
            true);
        Cursor = Cursors.Hand;
        Size = new Size(42, 22);
    }

    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); _hovered = false; Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); if (Enabled) { _hovered = true; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

    protected override void OnClick(EventArgs e)
    {
        if (Enabled)
            Checked = !Checked;
        base.OnClick(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
        {
            Checked = !Checked;
            e.Handled = true;
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var clearBrush = new SolidBrush(Parent is FluentCard ? FluentColors.CardBgBottom : (Parent?.BackColor ?? FluentColors.CanvasBg));
        e.Graphics.FillRectangle(clearBrush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var pill = new Rectangle(1, 1, Width - 3, Height - 3);
        int radius = pill.Height / 2;
        AppTheme theme = FluentColors.Current;

        using GraphicsPath path = FluentGraphics.CreateRoundedRectPath(pill, radius);

        if (_checked)
        {
            Color fillCol = !Enabled
                ? ControlPaint.Dark(theme.Accent, 0.25f)
                : (_hovered ? theme.AccentHover : theme.Accent);
            using var fill = new SolidBrush(fillCol);
            e.Graphics.FillPath(fill, path);

            int thumbSize = pill.Height - 6;
            var thumbRect = new Rectangle(pill.Right - thumbSize - 3, pill.Y + 3, thumbSize, thumbSize);
            using var thumb = new SolidBrush(theme.AccentText);
            e.Graphics.FillEllipse(thumb, thumbRect);
        }
        else
        {
            Color trackBg = _hovered && Enabled ? theme.ControlHover : theme.ControlFill;
            Color trackBorder = !Enabled ? theme.CardBorder : theme.TextMuted;
            using var fill = new SolidBrush(trackBg);
            using var border = new Pen(trackBorder, 1.3f);
            e.Graphics.FillPath(fill, path);
            e.Graphics.DrawPath(border, path);

            int thumbSize = pill.Height - 6;
            var thumbRect = new Rectangle(pill.X + 3, pill.Y + 3, thumbSize, thumbSize);
            using var thumb = new SolidBrush(!Enabled ? theme.TextMuted : theme.TextSecondary);
            e.Graphics.FillEllipse(thumb, thumbRect);
        }
    }
}

public sealed class FluentStatusBadge : Control
{
    private FluentVisualState _state = FluentVisualState.Stopped;

    public FluentVisualState State
    {
        get => _state;
        set { _state = value; Invalidate(); }
    }

    public FluentStatusBadge()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);
        Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold);
        Size = new Size(124, 28);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        FluentBackgroundPainter.PaintParentCanvasForChild(this, e.Graphics);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        AppTheme theme = FluentColors.Current;

        using GraphicsPath path = FluentGraphics.CreateRoundedRectPath(rect, rect.Height / 2);
        using var fill = new SolidBrush(theme.CardBg);
        using var border = new Pen(theme.CardBorder, 1f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);

        (Color dotColor, string label) = _state switch
        {
            FluentVisualState.Running => (theme.Success, "AKTİF"),
            FluentVisualState.Scanning => (theme.Scan, "TARANIYOR"),
            _ => (theme.SoftDangerText, "KAPALI")
        };

        int dotSize = 8;
        int dotY = (Height - dotSize) / 2;
        using var dotBrush = new SolidBrush(dotColor);
        e.Graphics.FillEllipse(dotBrush, 12, dotY, dotSize, dotSize);

        var textRect = new Rectangle(24, 0, Width - 28, Height);
        TextRenderer.DrawText(
            e.Graphics,
            label,
            Font,
            textRect,
            dotColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

public sealed class FluentMetricTile : Control
{
    private string _valueText = "0";
    private string _labelText = "TLS";
    private Color _accentColor = FluentColors.AccentBlue;
    private readonly Font _valueFont;
    private readonly Font _labelFont;

    public string ValueText
    {
        get => _valueText;
        set { if (_valueText != value) { _valueText = value; Invalidate(); } }
    }

    public string LabelText
    {
        get => _labelText;
        set { _labelText = value; Invalidate(); }
    }

    public Color AccentColor
    {
        get => _accentColor;
        set { _accentColor = value; Invalidate(); }
    }

    public FluentMetricTile()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);
        _valueFont = FluentGraphics.TryCreateFont("Segoe UI Variable Display", 14f, FontStyle.Bold);
        _labelFont = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.25f, FontStyle.Regular);
        Size = new Size(134, 66);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _valueFont.Dispose();
            _labelFont.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        FluentBackgroundPainter.PaintParentCanvasForChild(this, e.Graphics);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        AppTheme theme = FluentColors.Current;

        using GraphicsPath path = FluentGraphics.CreateRoundedRectPath(rect, 8);
        using var fill = new SolidBrush(theme.CardBg);
        using var border = new Pen(theme.CardBorder, 1f);
        e.Graphics.FillPath(fill, path);

        Region prevClip = e.Graphics.Clip;
        e.Graphics.SetClip(path);
        using var accentBrush = new SolidBrush(_accentColor);
        e.Graphics.FillRectangle(accentBrush, 0, 0, Width, 3);
        e.Graphics.Clip = prevClip;

        e.Graphics.DrawPath(border, path);

        var valueRect = new Rectangle(12, 9, Math.Max(20, Width - 22), Math.Max(26, (Height * 48) / 100));
        TextRenderer.DrawText(
            e.Graphics,
            _valueText,
            _valueFont,
            valueRect,
            theme.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        int labelTop = valueRect.Bottom + 1;
        var labelRect = new Rectangle(12, labelTop, Math.Max(20, Width - 22), Math.Max(18, Height - labelTop - 6));
        TextRenderer.DrawText(
            e.Graphics,
            _labelText,
            _labelFont,
            labelRect,
            theme.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

public sealed class FluentShieldIcon : Control
{
    private FluentVisualState _state = FluentVisualState.Stopped;

    public FluentVisualState State
    {
        get => _state;
        set { _state = value; Invalidate(); }
    }

    public FluentShieldIcon()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);
        Size = new Size(44, 44);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var clearBrush = new SolidBrush(FluentColors.CardBg);
        e.Graphics.FillRectangle(clearBrush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        AppTheme theme = FluentColors.Current;
        var box = new Rectangle(0, 0, Width - 1, Height - 1);
        using GraphicsPath boxPath = FluentGraphics.CreateRoundedRectPath(box, 10);
        using var boxFill = new SolidBrush(theme.ControlFill);
        using var boxBorder = new Pen(theme.ControlBorder, 1f);
        e.Graphics.FillPath(boxFill, boxPath);

        if (theme.Style == ThemeVisualStyle.FrutigerAero)
        {
            Region prev = e.Graphics.Clip;
            e.Graphics.SetClip(boxPath);
            var gloss = new Rectangle(0, 0, Width, Height / 2);
            using var glossBrush = new LinearGradientBrush(gloss, Color.FromArgb(130, 255, 255, 255), Color.FromArgb(10, 255, 255, 255), LinearGradientMode.Vertical);
            e.Graphics.FillRectangle(glossBrush, gloss);
            e.Graphics.Clip = prev;
        }

        e.Graphics.DrawPath(boxBorder, boxPath);

        Color iconCol = _state switch
        {
            FluentVisualState.Running => theme.Success,
            FluentVisualState.Scanning => theme.Scan,
            _ => theme.SoftDangerText
        };

        float cx = Width / 2f;
        float cy = Height / 2f;
        float s = Math.Min(Width, Height) / 44f;
        PointF[] shieldPts =
        [
            new(cx, cy - 11f * s),
            new(cx + 9f * s, cy - 7f * s),
            new(cx + 9f * s, cy + 1f * s),
            new(cx, cy + 11f * s),
            new(cx - 9f * s, cy + 1f * s),
            new(cx - 9f * s, cy - 7f * s)
        ];

        using var shieldPen = new Pen(iconCol, Math.Max(1.6f, 1.8f * s)) { LineJoin = LineJoin.Round };
        e.Graphics.DrawPolygon(shieldPen, shieldPts);

        if (_state == FluentVisualState.Running)
        {
            e.Graphics.DrawLines(shieldPen,
            [
                new PointF(cx - 4f * s, cy),
                new PointF(cx - 1f * s, cy + 3f * s),
                new PointF(cx + 4.5f * s, cy - 3f * s)
            ]);
        }
        else if (_state == FluentVisualState.Scanning)
        {
            e.Graphics.DrawEllipse(shieldPen, cx - 3.5f * s, cy - 3.5f * s, 7f * s, 7f * s);
        }
        else
        {
            e.Graphics.DrawLine(shieldPen, cx - 3.5f * s, cy - 3.5f * s, cx + 3.5f * s, cy + 3.5f * s);
            e.Graphics.DrawLine(shieldPen, cx + 3.5f * s, cy - 3.5f * s, cx - 3.5f * s, cy + 3.5f * s);
        }
    }
}

public sealed class FluentTabBar : Control
{
    private string[] _tabs = ["Genel", "Gelişmiş"];
    private int _selectedIndex;
    private int _hoveredIndex = -1;
    private readonly Font _activeFont;

    public string[] Tabs
    {
        get => _tabs;
        set
        {
            _tabs = value is { Length: > 0 } ? value : ["Genel"];
            if (_selectedIndex >= _tabs.Length)
                _selectedIndex = 0;
            Invalidate();
        }
    }

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            int clamped = Math.Clamp(value, 0, Math.Max(0, _tabs.Length - 1));
            if (_selectedIndex == clamped)
                return;
            _selectedIndex = clamped;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? SelectedIndexChanged;

    public FluentTabBar()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor
            | ControlStyles.Selectable,
            true);
        Cursor = Cursors.Hand;
        Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9.5f, FontStyle.Regular);
        _activeFont = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9.5f, FontStyle.Bold);
        Size = new Size(480, 36);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _activeFont.Dispose();
        base.Dispose(disposing);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Left && _selectedIndex > 0)
        {
            SelectedIndex--;
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Right && _selectedIndex < _tabs.Length - 1)
        {
            SelectedIndex++;
            e.Handled = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int idx = HitTestTab(e.X);
        if (idx != _hoveredIndex)
        {
            _hoveredIndex = idx;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoveredIndex != -1)
        {
            _hoveredIndex = -1;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            int idx = HitTestTab(e.X);
            if (idx >= 0)
                SelectedIndex = idx;
        }
    }

    private int HitTestTab(int x)
    {
        if (_tabs.Length == 0 || Width <= 8)
            return -1;
        int innerW = Width - 8;
        int tabW = innerW / _tabs.Length;
        int idx = (x - 4) / Math.Max(1, tabW);
        return idx >= 0 && idx < _tabs.Length ? idx : -1;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        FluentBackgroundPainter.PaintParentCanvasForChild(this, e.Graphics);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        AppTheme theme = FluentColors.Current;
        var outer = new Rectangle(0, 0, Width - 1, Height - 1);
        using GraphicsPath outerPath = FluentGraphics.CreateRoundedRectPath(outer, 8);

        Color containerBg = theme.IsLight ? ControlPaint.Dark(theme.CardBg, 0.04f) : ControlPaint.Dark(theme.CardBg, 0.08f);
        using var outerFill = new SolidBrush(containerBg);
        using var outerBorder = new Pen(theme.CardBorder, 1f);
        e.Graphics.FillPath(outerFill, outerPath);
        e.Graphics.DrawPath(outerBorder, outerPath);

        if (_tabs.Length == 0)
            return;

        int pad = 4;
        int gap = 4;
        int totalInnerW = Width - (pad * 2) - (gap * (_tabs.Length - 1));
        int tabW = totalInnerW / _tabs.Length;
        int tabH = Height - (pad * 2);

        for (int i = 0; i < _tabs.Length; i++)
        {
            int x = pad + i * (tabW + gap);
            int w = (i == _tabs.Length - 1) ? (Width - pad - x) : tabW;
            var tabRect = new Rectangle(x, pad, w - 1, tabH - 1);

            bool active = i == _selectedIndex;
            bool hovered = !active && i == _hoveredIndex;

            if (active)
            {
                using GraphicsPath tabPath = FluentGraphics.CreateRoundedRectPath(tabRect, 6);
                using var activeFill = new SolidBrush(theme.CardBg);
                using var activeBorder = new Pen(theme.ControlBorder, 1f);
                e.Graphics.FillPath(activeFill, tabPath);
                e.Graphics.DrawPath(activeBorder, tabPath);

                int indW = Math.Min(36, Math.Max(18, w / 4));
                int indX = x + (w - indW) / 2;
                using var indBrush = new SolidBrush(theme.Accent);
                e.Graphics.FillRectangle(indBrush, indX, tabRect.Bottom - 2, indW, 2);
            }
            else if (hovered)
            {
                using GraphicsPath tabPath = FluentGraphics.CreateRoundedRectPath(tabRect, 6);
                using var hoverFill = new SolidBrush(theme.ControlHover);
                e.Graphics.FillPath(hoverFill, tabPath);
            }

            Color textCol = active
                ? theme.TextPrimary
                : (hovered ? theme.TextSecondary : theme.TextMuted);

            TextRenderer.DrawText(
                e.Graphics,
                _tabs[i],
                active ? _activeFont : Font,
                new Rectangle(x, pad, w, tabH),
                textCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}

public sealed class FluentDropdown : Control
{
    private int _selectedIndex = -1;
    private bool _hovered;
    private bool _pressed;
    private bool _isOpen;
    private DateTime _lastClosedUtc = DateTime.MinValue;
    private ToolStripDropDownMenu? _activeDropDown;
    private readonly Font _menuFont;
    private readonly Font _menuActiveFont;

    public List<object> Items { get; } = [];

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            int next = value >= 0 && value < Items.Count ? value : -1;
            if (_selectedIndex != next)
            {
                _selectedIndex = next;
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public object? SelectedItem
    {
        get => _selectedIndex >= 0 && _selectedIndex < Items.Count ? Items[_selectedIndex] : null;
        set
        {
            if (value == null)
            {
                SelectedIndex = -1;
                return;
            }

            int idx = Items.IndexOf(value);
            if (idx >= 0)
                SelectedIndex = idx;
        }
    }

    public event EventHandler? SelectedIndexChanged;

    public FluentDropdown()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor
            | ControlStyles.Selectable,
            true);
        Cursor = Cursors.Hand;
        Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9.25f, FontStyle.Regular);
        _menuFont = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9.25f, FontStyle.Regular);
        _menuActiveFont = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9.25f, FontStyle.Bold);
        Size = new Size(220, 32);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _activeDropDown?.Dispose();
            _activeDropDown = null;
            _menuFont.Dispose();
            _menuActiveFont.Dispose();
        }
        base.Dispose(disposing);
    }

    public void RefreshTheme()
    {
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _hovered = false;
        _pressed = false;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (Enabled)
        {
            _hovered = true;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        _pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || e.Button != MouseButtons.Left)
            return;

        Focus();
        _pressed = true;
        Invalidate();

        if (_isOpen)
        {
            _activeDropDown?.Close();
            return;
        }

        // Clicking the control while popup just auto-closed shouldn't immediately reopen it.
        if ((DateTime.UtcNow - _lastClosedUtc).TotalMilliseconds < 180)
            return;

        ShowDropDown();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _pressed = false;
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled || Items.Count == 0)
            return;

        if (e.KeyCode == Keys.Down)
        {
            SelectedIndex = Math.Min(Items.Count - 1, _selectedIndex + 1);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Up)
        {
            SelectedIndex = Math.Max(0, _selectedIndex - 1);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
        {
            ShowDropDown();
            e.Handled = true;
        }
    }

    private void ShowDropDown()
    {
        if (Items.Count == 0 || !Enabled)
            return;

        _activeDropDown?.Dispose();
        AppTheme theme = FluentColors.Current;

        var menu = new ToolStripDropDownMenu
        {
            AutoClose = true,
            ShowImageMargin = false,
            ShowCheckMargin = false,
            Padding = new Padding(4),
            BackColor = theme.CardBg,
            ForeColor = theme.TextPrimary,
            DropShadowEnabled = true,
            Renderer = new FluentDropdownMenuRenderer()
        };

        int maxItemW = Width - 8;
        using (Graphics g = CreateGraphics())
        {
            foreach (object item in Items)
            {
                string text = item?.ToString() ?? string.Empty;
                Size measured = TextRenderer.MeasureText(g, text, _menuActiveFont);
                maxItemW = Math.Max(maxItemW, measured.Width + 32);
            }
        }
        int itemWidth = Math.Min(Math.Max(Width - 8, maxItemW), 640);

        for (int i = 0; i < Items.Count; i++)
        {
            int capturedIndex = i;
            bool isSelected = i == _selectedIndex;
            string label = Items[i]?.ToString() ?? string.Empty;

            var menuItem = new ToolStripMenuItem(label)
            {
                AutoSize = false,
                Size = new Size(itemWidth, 30),
                Font = isSelected ? _menuActiveFont : _menuFont,
                ForeColor = isSelected ? theme.TextPrimary : theme.TextSecondary,
                Checked = isSelected,
                Tag = isSelected ? "selected" : null
            };
            menuItem.Click += (_, _) =>
            {
                SelectedIndex = capturedIndex;
                Invalidate();
            };
            menu.Items.Add(menuItem);
        }

        menu.Closed += (_, _) =>
        {
            _isOpen = false;
            _pressed = false;
            _lastClosedUtc = DateTime.UtcNow;
            Invalidate();
        };

        _activeDropDown = menu;
        _isOpen = true;
        Invalidate();
        menu.Show(this, new Point(0, Height + 3));
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        AppTheme theme = FluentColors.Current;
        if (Parent is FluentCard card && theme.CardBg != theme.CardBgBottom)
        {
            var cardRect = new Rectangle(-Left, -Top, Math.Max(1, card.Width - 1), Math.Max(1, card.Height - 1));
            using var grad = new LinearGradientBrush(cardRect, theme.CardBg, theme.CardBgBottom, LinearGradientMode.Vertical);
            e.Graphics.FillRectangle(grad, ClientRectangle);
            return;
        }

        Color parentBg = Parent is FluentCard ? theme.CardBgBottom : (Parent?.BackColor ?? theme.CanvasTop);
        using var clearBrush = new SolidBrush(parentBg);
        e.Graphics.FillRectangle(clearBrush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width <= 2 || rect.Height <= 2)
            return;

        AppTheme theme = FluentColors.Current;
        Color bg = !Enabled
            ? (theme.IsLight ? Color.FromArgb(236, 238, 242) : Color.FromArgb(38, 40, 44))
            : (_pressed ? theme.ControlPressed : (_hovered || _isOpen ? theme.ControlHover : theme.ControlFill));
        Color borderCol = !Enabled
            ? theme.Divider
            : (_isOpen ? theme.Accent : (_hovered ? theme.TextMuted : theme.ControlBorder));
        Color fg = !Enabled ? theme.TextMuted : theme.TextPrimary;
        Color chevronCol = !Enabled ? theme.TextMuted : (_isOpen ? theme.Accent : theme.TextSecondary);

        using GraphicsPath path = FluentGraphics.CreateRoundedRectPath(rect, 6);
        using var fillBrush = new SolidBrush(bg);
        e.Graphics.FillPath(fillBrush, path);

        if (theme.Style == ThemeVisualStyle.FrutigerAero && Enabled)
        {
            Region prev = e.Graphics.Clip;
            e.Graphics.SetClip(path);
            var gloss = new Rectangle(0, 0, Width, Height / 2);
            using var glossBrush = new LinearGradientBrush(gloss, Color.FromArgb(80, 255, 255, 255), Color.FromArgb(5, 255, 255, 255), LinearGradientMode.Vertical);
            e.Graphics.FillRectangle(glossBrush, gloss);
            e.Graphics.Clip = prev;
        }

        using var borderPen = new Pen(borderCol, _isOpen ? 1.4f : 1f);
        e.Graphics.DrawPath(borderPen, path);

        string text = SelectedItem?.ToString() ?? string.Empty;
        var textRect = new Rectangle(12, 0, Math.Max(10, Width - 38), Height);
        TextRenderer.DrawText(
            e.Graphics,
            text,
            Font,
            textRect,
            fg,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        // Crisp custom chevron icon on the right
        float cx = Width - 16f;
        float cy = Height / 2f;
        using var chevronPen = new Pen(chevronCol, 1.6f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        if (_isOpen)
        {
            e.Graphics.DrawLines(chevronPen,
            [
                new PointF(cx - 4f, cy + 2f),
                new PointF(cx, cy - 2f),
                new PointF(cx + 4f, cy + 2f)
            ]);
        }
        else
        {
            e.Graphics.DrawLines(chevronPen,
            [
                new PointF(cx - 4f, cy - 2f),
                new PointF(cx, cy + 2f),
                new PointF(cx + 4f, cy - 2f)
            ]);
        }
    }
}

internal sealed class FluentDropdownMenuRenderer : ToolStripProfessionalRenderer
{
    public FluentDropdownMenuRenderer() : base(new FluentDropdownColorTable())
    {
        RoundedEdges = true;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        AppTheme theme = FluentColors.Current;
        using var bg = new SolidBrush(theme.CardBg);
        e.Graphics.FillRectangle(bg, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        AppTheme theme = FluentColors.Current;
        var rect = new Rectangle(0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
        using var pen = new Pen(theme.ControlBorder, 1f);
        e.Graphics.DrawRectangle(pen, rect);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        AppTheme theme = FluentColors.Current;
        var itemRect = new Rectangle(2, 1, Math.Max(4, e.Item.Width - 4), Math.Max(4, e.Item.Height - 2));
        bool selectedItem = ReferenceEquals(e.Item.Tag as string, "selected");

        if (e.Item.Selected || selectedItem)
        {
            Color fill = e.Item.Selected ? theme.ControlHover : theme.ControlFill;
            using GraphicsPath path = FluentGraphics.CreateRoundedRectPath(itemRect, 5);
            using var brush = new SolidBrush(fill);
            e.Graphics.FillPath(brush, path);
        }

        if (selectedItem)
        {
            using var pill = new SolidBrush(theme.Accent);
            e.Graphics.FillRectangle(pill, itemRect.X + 3, itemRect.Y + 6, 3, Math.Max(6, itemRect.Height - 12));
        }
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        AppTheme theme = FluentColors.Current;
        bool selectedItem = ReferenceEquals(e.Item.Tag as string, "selected");
        Color fg = selectedItem ? theme.TextPrimary : (e.Item.Selected ? theme.TextPrimary : theme.TextSecondary);

        var rect = new Rectangle(12, 0, Math.Max(10, e.Item.Width - 20), e.Item.Height);
        TextRenderer.DrawText(
            e.Graphics,
            e.Text,
            e.TextFont,
            rect,
            fg,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}

internal sealed class FluentDropdownColorTable : ProfessionalColorTable
{
    public override Color MenuBorder => FluentColors.ControlBorder;
    public override Color ToolStripDropDownBackground => FluentColors.CardBg;
    public override Color ImageMarginGradientBegin => FluentColors.CardBg;
    public override Color ImageMarginGradientMiddle => FluentColors.CardBg;
    public override Color ImageMarginGradientEnd => FluentColors.CardBg;
}
