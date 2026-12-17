using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DPIAraci;

public enum ThemeVisualStyle
{
    Fluent,
    FrutigerAero,
    Vaporwave
}

public sealed class AppTheme
{
    public string Name { get; init; } = "Fluent 2 Koyu";
    public bool IsLight { get; init; }
    public ThemeVisualStyle Style { get; init; } = ThemeVisualStyle.Fluent;

    public Color CanvasTop { get; init; }
    public Color CanvasBottom { get; init; }
    public Color CardBg { get; init; }
    public Color CardBgBottom { get; init; }
    public Color CardBorder { get; init; }
    public Color CardTopHighlight { get; init; }

    public Color ControlFill { get; init; }
    public Color ControlHover { get; init; }
    public Color ControlPressed { get; init; }
    public Color ControlBorder { get; init; }
    public Color Divider { get; init; }

    public Color Accent { get; init; }
    public Color AccentHover { get; init; }
    public Color AccentPressed { get; init; }
    public Color AccentText { get; init; }

    public Color Success { get; init; }
    public Color Danger { get; init; }
    public Color DangerHover { get; init; }
    public Color DangerPressed { get; init; }
    public Color SoftDangerText { get; init; }
    public Color Warning { get; init; }
    public Color Scan { get; init; }

    public Color TextPrimary { get; init; }
    public Color TextSecondary { get; init; }
    public Color TextMuted { get; init; }
    public Color LogBg { get; init; }

    public override string ToString() => Name;
}

public static class ThemeCssParser
{
    private static readonly Regex CommentRegex = new(@"/\*[\s\S]*?\*/", RegexOptions.Compiled);
    private static readonly Regex VarRegex = new(@"--([a-zA-Z0-9\-]+)\s*:\s*([^;\}]+)\s*[;\}]", RegexOptions.Compiled);

    public static AppTheme Parse(string cssContent, AppTheme fallback)
    {
        if (string.IsNullOrWhiteSpace(cssContent))
            return fallback;

        string stripped = CommentRegex.Replace(cssContent, string.Empty);
        var vars = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match m in VarRegex.Matches(stripped))
        {
            string key = m.Groups[1].Value.Trim();
            string val = m.Groups[2].Value.Trim();
            vars[key] = val;
        }

        string name = vars.TryGetValue("name", out var n) && !string.IsNullOrWhiteSpace(n)
            ? n.Trim('"', '\'', ' ')
            : fallback.Name;

        bool isLight = vars.TryGetValue("light", out var l)
            ? string.Equals(l.Trim(), "true", StringComparison.OrdinalIgnoreCase)
            : fallback.IsLight;

        ThemeVisualStyle style = fallback.Style;
        if (vars.TryGetValue("style", out var s))
        {
            style = s.Trim().ToLowerInvariant() switch
            {
                "aero" or "frutiger-aero" or "frutigeraero" => ThemeVisualStyle.FrutigerAero,
                "vaporwave" or "synthwave" => ThemeVisualStyle.Vaporwave,
                "fluent" => ThemeVisualStyle.Fluent,
                _ => fallback.Style
            };
        }

        Color canvasTop = GetColor(vars, "canvas-top", GetColor(vars, "canvas", fallback.CanvasTop));
        Color canvasBottom = GetColor(vars, "canvas-bottom", canvasTop == fallback.CanvasTop ? fallback.CanvasBottom : canvasTop);
        Color cardBg = GetColor(vars, "card-bg", fallback.CardBg);
        Color cardBgBottom = GetColor(vars, "card-bg-bottom", cardBg == fallback.CardBg ? fallback.CardBgBottom : cardBg);

        return new AppTheme
        {
            Name = name,
            IsLight = isLight,
            Style = style,
            CanvasTop = canvasTop,
            CanvasBottom = canvasBottom,
            CardBg = cardBg,
            CardBgBottom = cardBgBottom,
            CardBorder = GetColor(vars, "card-border", fallback.CardBorder),
            CardTopHighlight = GetColor(vars, "card-highlight", fallback.CardTopHighlight),
            ControlFill = GetColor(vars, "control-fill", fallback.ControlFill),
            ControlHover = GetColor(vars, "control-hover", fallback.ControlHover),
            ControlPressed = GetColor(vars, "control-pressed", fallback.ControlPressed),
            ControlBorder = GetColor(vars, "control-border", fallback.ControlBorder),
            Divider = GetColor(vars, "divider", fallback.Divider),
            Accent = GetColor(vars, "accent", fallback.Accent),
            AccentHover = GetColor(vars, "accent-hover", fallback.AccentHover),
            AccentPressed = GetColor(vars, "accent-pressed", fallback.AccentPressed),
            AccentText = GetColor(vars, "accent-text", fallback.AccentText),
            Success = GetColor(vars, "success", fallback.Success),
            Danger = GetColor(vars, "danger", fallback.Danger),
            DangerHover = GetColor(vars, "danger-hover", fallback.DangerHover),
            DangerPressed = GetColor(vars, "danger-pressed", fallback.DangerPressed),
            SoftDangerText = GetColor(vars, "soft-danger", fallback.SoftDangerText),
            Warning = GetColor(vars, "warning", fallback.Warning),
            Scan = GetColor(vars, "scan", fallback.Scan),
            TextPrimary = GetColor(vars, "text-primary", fallback.TextPrimary),
            TextSecondary = GetColor(vars, "text-secondary", fallback.TextSecondary),
            TextMuted = GetColor(vars, "text-muted", fallback.TextMuted),
            LogBg = GetColor(vars, "log-bg", fallback.LogBg)
        };
    }

    private static Color GetColor(Dictionary<string, string> vars, string key, Color fallback)
    {
        if (!vars.TryGetValue(key, out string? raw))
            return fallback;

        string hex = raw.Trim();
        if (!hex.StartsWith('#'))
            return fallback;

        string digits = hex[1..];
        if (digits.Length == 6 && uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb))
        {
            return Color.FromArgb(255, (int)((rgb >> 16) & 0xFF), (int)((rgb >> 8) & 0xFF), (int)(rgb & 0xFF));
        }

        if (digits.Length == 3 && uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint shortRgb))
        {
            int r = (int)(((shortRgb >> 8) & 0xF) * 17);
            int g = (int)(((shortRgb >> 4) & 0xF) * 17);
            int b = (int)((shortRgb & 0xF) * 17);
            return Color.FromArgb(255, r, g, b);
        }

        return fallback;
    }
}

public static class ThemeManager
{
    public static string DefaultThemesDirectory => Path.Combine(AppContext.BaseDirectory, "themes");

    public static AppTheme FluentDark { get; } = new()
    {
        Name = "Fluent 2 Koyu",
        IsLight = false,
        Style = ThemeVisualStyle.Fluent,
        CanvasTop = Color.FromArgb(32, 32, 32),
        CanvasBottom = Color.FromArgb(32, 32, 32),
        CardBg = Color.FromArgb(43, 43, 43),
        CardBgBottom = Color.FromArgb(43, 43, 43),
        CardBorder = Color.FromArgb(58, 58, 58),
        CardTopHighlight = Color.FromArgb(70, 70, 70),
        ControlFill = Color.FromArgb(52, 52, 52),
        ControlHover = Color.FromArgb(62, 62, 62),
        ControlPressed = Color.FromArgb(43, 43, 43),
        ControlBorder = Color.FromArgb(72, 72, 72),
        Divider = Color.FromArgb(56, 56, 56),
        Accent = Color.FromArgb(96, 205, 255),
        AccentHover = Color.FromArgb(122, 214, 255),
        AccentPressed = Color.FromArgb(76, 194, 255),
        AccentText = Color.FromArgb(10, 10, 10),
        Success = Color.FromArgb(108, 203, 95),
        Danger = Color.FromArgb(196, 43, 28),
        DangerHover = Color.FromArgb(216, 59, 42),
        DangerPressed = Color.FromArgb(164, 35, 22),
        SoftDangerText = Color.FromArgb(255, 153, 164),
        Warning = Color.FromArgb(255, 185, 0),
        Scan = Color.FromArgb(197, 138, 249),
        TextPrimary = Color.FromArgb(255, 255, 255),
        TextSecondary = Color.FromArgb(200, 200, 200),
        TextMuted = Color.FromArgb(142, 142, 142),
        LogBg = Color.FromArgb(27, 27, 27)
    };

    public static AppTheme FluentLight { get; } = new()
    {
        Name = "Fluent 2 Açık",
        IsLight = true,
        Style = ThemeVisualStyle.Fluent,
        CanvasTop = Color.FromArgb(243, 243, 243),
        CanvasBottom = Color.FromArgb(243, 243, 243),
        CardBg = Color.FromArgb(255, 255, 255),
        CardBgBottom = Color.FromArgb(255, 255, 255),
        CardBorder = Color.FromArgb(224, 224, 224),
        CardTopHighlight = Color.FromArgb(255, 255, 255),
        ControlFill = Color.FromArgb(248, 248, 248),
        ControlHover = Color.FromArgb(236, 236, 236),
        ControlPressed = Color.FromArgb(226, 226, 226),
        ControlBorder = Color.FromArgb(208, 208, 208),
        Divider = Color.FromArgb(229, 229, 229),
        Accent = Color.FromArgb(0, 103, 192),
        AccentHover = Color.FromArgb(16, 118, 206),
        AccentPressed = Color.FromArgb(0, 86, 164),
        AccentText = Color.FromArgb(255, 255, 255),
        Success = Color.FromArgb(15, 123, 15),
        Danger = Color.FromArgb(196, 43, 28),
        DangerHover = Color.FromArgb(212, 61, 45),
        DangerPressed = Color.FromArgb(164, 35, 22),
        SoftDangerText = Color.FromArgb(196, 43, 28),
        Warning = Color.FromArgb(157, 93, 0),
        Scan = Color.FromArgb(136, 72, 200),
        TextPrimary = Color.FromArgb(26, 26, 26),
        TextSecondary = Color.FromArgb(68, 68, 68),
        TextMuted = Color.FromArgb(110, 110, 110),
        LogBg = Color.FromArgb(248, 249, 251)
    };

    public static AppTheme FrutigerAero { get; } = new()
    {
        Name = "Frutiger Aero",
        IsLight = true,
        Style = ThemeVisualStyle.FrutigerAero,
        CanvasTop = Color.FromArgb(214, 243, 255),
        CanvasBottom = Color.FromArgb(156, 224, 255),
        CardBg = Color.FromArgb(242, 252, 255),
        CardBgBottom = Color.FromArgb(220, 245, 255),
        CardBorder = Color.FromArgb(125, 211, 252),
        CardTopHighlight = Color.FromArgb(255, 255, 255),
        ControlFill = Color.FromArgb(230, 248, 255),
        ControlHover = Color.FromArgb(208, 240, 255),
        ControlPressed = Color.FromArgb(186, 230, 253),
        ControlBorder = Color.FromArgb(94, 194, 245),
        Divider = Color.FromArgb(168, 225, 250),
        Accent = Color.FromArgb(2, 132, 199),
        AccentHover = Color.FromArgb(14, 150, 218),
        AccentPressed = Color.FromArgb(3, 105, 161),
        AccentText = Color.FromArgb(255, 255, 255),
        Success = Color.FromArgb(22, 163, 74),
        Danger = Color.FromArgb(220, 38, 38),
        DangerHover = Color.FromArgb(239, 68, 68),
        DangerPressed = Color.FromArgb(185, 28, 28),
        SoftDangerText = Color.FromArgb(190, 24, 36),
        Warning = Color.FromArgb(217, 119, 6),
        Scan = Color.FromArgb(14, 116, 144),
        TextPrimary = Color.FromArgb(15, 41, 64),
        TextSecondary = Color.FromArgb(30, 68, 99),
        TextMuted = Color.FromArgb(72, 110, 140),
        LogBg = Color.FromArgb(236, 249, 255)
    };

    public static AppTheme Vaporwave { get; } = new()
    {
        Name = "Vaporwave",
        IsLight = false,
        Style = ThemeVisualStyle.Vaporwave,
        CanvasTop = Color.FromArgb(20, 8, 38),
        CanvasBottom = Color.FromArgb(42, 14, 74),
        CardBg = Color.FromArgb(30, 16, 56),
        CardBgBottom = Color.FromArgb(40, 20, 75),
        CardBorder = Color.FromArgb(126, 46, 178),
        CardTopHighlight = Color.FromArgb(255, 79, 216),
        ControlFill = Color.FromArgb(45, 22, 82),
        ControlHover = Color.FromArgb(62, 30, 110),
        ControlPressed = Color.FromArgb(34, 16, 62),
        ControlBorder = Color.FromArgb(170, 64, 214),
        Divider = Color.FromArgb(88, 36, 134),
        Accent = Color.FromArgb(0, 245, 212),
        AccentHover = Color.FromArgb(64, 255, 229),
        AccentPressed = Color.FromArgb(0, 208, 180),
        AccentText = Color.FromArgb(18, 8, 34),
        Success = Color.FromArgb(0, 245, 212),
        Danger = Color.FromArgb(255, 56, 140),
        DangerHover = Color.FromArgb(255, 92, 162),
        DangerPressed = Color.FromArgb(214, 34, 110),
        SoftDangerText = Color.FromArgb(255, 112, 214),
        Warning = Color.FromArgb(255, 214, 10),
        Scan = Color.FromArgb(255, 79, 216),
        TextPrimary = Color.FromArgb(250, 240, 255),
        TextSecondary = Color.FromArgb(222, 196, 248),
        TextMuted = Color.FromArgb(174, 138, 214),
        LogBg = Color.FromArgb(17, 7, 32)
    };

    public static AppTheme Matrix { get; } = new()
    {
        Name = "Matrix",
        IsLight = false,
        Style = ThemeVisualStyle.Fluent,
        CanvasTop = Color.FromArgb(8, 12, 8),
        CanvasBottom = Color.FromArgb(8, 12, 8),
        CardBg = Color.FromArgb(14, 23, 14),
        CardBgBottom = Color.FromArgb(14, 23, 14),
        CardBorder = Color.FromArgb(26, 78, 38),
        CardTopHighlight = Color.FromArgb(0, 175, 72),
        ControlFill = Color.FromArgb(18, 32, 20),
        ControlHover = Color.FromArgb(26, 48, 30),
        ControlPressed = Color.FromArgb(12, 22, 14),
        ControlBorder = Color.FromArgb(36, 112, 52),
        Divider = Color.FromArgb(24, 68, 34),
        Accent = Color.FromArgb(0, 255, 102),
        AccentHover = Color.FromArgb(84, 255, 150),
        AccentPressed = Color.FromArgb(0, 212, 84),
        AccentText = Color.FromArgb(4, 16, 8),
        Success = Color.FromArgb(0, 255, 102),
        Danger = Color.FromArgb(210, 42, 42),
        DangerHover = Color.FromArgb(230, 62, 62),
        DangerPressed = Color.FromArgb(172, 30, 30),
        SoftDangerText = Color.FromArgb(255, 120, 120),
        Warning = Color.FromArgb(255, 210, 64),
        Scan = Color.FromArgb(64, 224, 208),
        TextPrimary = Color.FromArgb(224, 255, 232),
        TextSecondary = Color.FromArgb(164, 230, 182),
        TextMuted = Color.FromArgb(98, 164, 116),
        LogBg = Color.FromArgb(5, 9, 5)
    };

    public static List<AppTheme> LoadAllThemes(string? themesDir = null)
    {
        var list = new List<AppTheme>
        {
            FluentDark,
            FluentLight,
            FrutigerAero,
            Vaporwave,
            Matrix
        };

        string dir = string.IsNullOrWhiteSpace(themesDir) ? DefaultThemesDirectory : themesDir;
        if (!Directory.Exists(dir))
            return list;

        try
        {
            foreach (string file in Directory.GetFiles(dir, "*.css").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    string css = File.ReadAllText(file);
                    AppTheme parsed = ThemeCssParser.Parse(css, FluentDark);
                    if (string.IsNullOrWhiteSpace(parsed.Name))
                        continue;

                    int existing = list.FindIndex(t => string.Equals(t.Name, parsed.Name, StringComparison.OrdinalIgnoreCase));
                    if (existing >= 0)
                        list[existing] = parsed;
                    else
                        list.Add(parsed);
                }
                catch
                {
                }
            }
        }
        catch
        {
        }

        return list;
    }

    public static AppTheme FindByName(IReadOnlyList<AppTheme> themes, string? name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            foreach (AppTheme t in themes)
            {
                if (string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase))
                    return t;
            }
        }
        return themes.Count > 0 ? themes[0] : FluentDark;
    }
}
