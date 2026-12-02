using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Nop.Plugin.Widgets.ThemeColors.Services;

/// <summary>
/// Turns the color settings into CSS custom properties for the AtlasCommerce theme
/// </summary>
public static partial class ThemePalette
{
    #region Presets

    /// <summary>
    /// A named set of colors, keyed by settings property name
    /// </summary>
    public record Preset(string Key, string Name, IReadOnlyDictionary<string, string> Colors);

    private static Preset Make(string key, string name, string primary, string primaryDark, string heading,
        string accent, string price, string sale, string text, string soft) =>
        new(key, name, new Dictionary<string, string>
        {
            [nameof(ThemeColorsSettings.PrimaryColor)] = primary,
            [nameof(ThemeColorsSettings.PrimaryDarkColor)] = primaryDark,
            [nameof(ThemeColorsSettings.HeadingColor)] = heading,
            [nameof(ThemeColorsSettings.AccentColor)] = accent,
            [nameof(ThemeColorsSettings.PriceColor)] = price,
            [nameof(ThemeColorsSettings.SaleColor)] = sale,
            [nameof(ThemeColorsSettings.TextColor)] = text,
            [nameof(ThemeColorsSettings.SoftBackgroundColor)] = soft
        });

    /// <summary>
    /// The theme's own colors (as shipped in atlas.skin.css)
    /// </summary>
    public static Preset Default { get; } =
        Make("atlas", "Atlas blue (theme default)", "#0053e2", "#002e99", "#001e60", "#ffc220", "#2a8703", "#ea1100", "#2e2f32", "#f2f8fd");

    /// <summary>
    /// Ready-made palettes offered on the configuration page. Each primary passes 4.5:1 contrast with white text.
    /// </summary>
    public static IReadOnlyList<Preset> Presets { get; } =
    [
        Default,
        Make("forest", "Forest green", "#1b6e3a", "#0f4d27", "#0b3320", "#f2b705", "#2a8703", "#d62d20", "#2e2f32", "#f1f8f3"),
        Make("crimson", "Crimson", "#c8102e", "#8f0b21", "#5c0715", "#ffc220", "#2a8703", "#c8102e", "#2e2f32", "#fdf3f4"),
        Make("charcoal", "Charcoal and orange", "#2b2f36", "#16181c", "#111316", "#ff7a00", "#2a8703", "#e03100", "#2e2f32", "#f4f5f6"),
        Make("violet", "Violet", "#5b2bd6", "#3d1a99", "#26105f", "#ffc220", "#2a8703", "#e0115f", "#2e2f32", "#f5f2fe"),
        Make("teal", "Teal", "#00737a", "#004f54", "#003236", "#ffb81c", "#2a8703", "#d93025", "#2e2f32", "#eff8f8")
    ];

    #endregion

    #region Color helpers

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexRegex();

    /// <summary>
    /// Whether the value is a "#rrggbb" color. Only such values ever reach the page, which keeps the inline style safe.
    /// </summary>
    public static bool IsValidHex(string value) => value is not null && HexRegex().IsMatch(value);

    /// <summary>
    /// Normalizes user input ("0053E2", " #0053e2 ") to "#0053e2"; returns null when empty
    /// </summary>
    public static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        value = value.Trim();
        if (!value.StartsWith('#'))
            value = "#" + value;

        //expand the short form (#abc)
        if (value.Length == 4 && Uri.IsHexDigit(value[1]) && Uri.IsHexDigit(value[2]) && Uri.IsHexDigit(value[3]))
            value = $"#{value[1]}{value[1]}{value[2]}{value[2]}{value[3]}{value[3]}";

        return value.ToLowerInvariant();
    }

    private static (int R, int G, int B) Parse(string hex) => (
        int.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber),
        int.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber),
        int.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber));

    /// <summary>
    /// Mixes <paramref name="amount"/> (0..1) of <paramref name="with"/> into <paramref name="hex"/>
    /// </summary>
    public static string Mix(string hex, string with, double amount)
    {
        var (r1, g1, b1) = Parse(hex);
        var (r2, g2, b2) = Parse(with);
        int Blend(int a, int b) => (int)Math.Round(a + (b - a) * amount);
        return $"#{Blend(r1, r2):x2}{Blend(g1, g2):x2}{Blend(b1, b2):x2}";
    }

    #endregion

    #region CSS

    /// <summary>
    /// Builds the :root override for the storefront; null when nothing needs overriding
    /// </summary>
    public static string BuildCss(ThemeColorsSettings settings)
    {
        if (settings is null || !settings.Enabled)
            return null;

        var vars = new List<(string Name, string Value)>();

        void Add(string value, params (string Name, Func<string, string> Derive)[] targets)
        {
            if (!IsValidHex(value))
                return;
            foreach (var (name, derive) in targets)
                vars.Add((name, derive(value)));
        }

        static string Same(string v) => v;

        //--ac-* is used by atlas.skin.css and the promotions plugin, --atlas-* by atlas.css
        Add(settings.PrimaryColor,
            ("--ac-blue", Same),
            ("--ac-blue-hover", v => Mix(v, "#000000", 0.07)),
            ("--ac-blue-tint", v => Mix(v, "#ffffff", 0.91)),
            ("--ac-blue-line", v => Mix(v, "#ffffff", 0.79)),
            ("--atlas-primary", Same),
            ("--atlas-primary-soft", v => Mix(v, "#ffffff", 0.91)));
        Add(settings.PrimaryDarkColor,
            ("--ac-blue-dark", Same),
            ("--atlas-primary-strong", Same),
            ("--atlas-link", Same));
        Add(settings.HeadingColor, ("--ac-navy", Same));
        Add(settings.AccentColor,
            ("--ac-yellow", Same),
            ("--atlas-accent", Same),
            ("--atlas-accent-strong", v => Mix(v, "#000000", 0.06)));
        Add(settings.PriceColor,
            ("--ac-green", Same),
            ("--ac-green-dark", v => Mix(v, "#000000", 0.09)),
            ("--atlas-success", Same));
        Add(settings.SaleColor, ("--ac-red", Same));
        Add(settings.TextColor,
            ("--ac-ink", Same),
            ("--atlas-ink", Same));
        Add(settings.SoftBackgroundColor, ("--ac-bg-soft", Same));

        if (vars.Count == 0)
            return null;

        //html:root outranks the theme's plain :root, whatever order the stylesheets load in
        var css = new StringBuilder("html:root{");
        foreach (var (name, value) in vars)
            css.Append(name).Append(':').Append(value).Append(';');
        css.Append('}');

        return css.ToString();
    }

    #endregion
}
