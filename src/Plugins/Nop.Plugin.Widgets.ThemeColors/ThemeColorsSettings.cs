using Nop.Core.Configuration;

namespace Nop.Plugin.Widgets.ThemeColors;

/// <summary>
/// Storefront color settings. Each color is a "#rrggbb" value; an empty value keeps the theme's own color.
/// </summary>
public class ThemeColorsSettings : ISettings
{
    /// <summary>Whether the custom colors are applied to the storefront</summary>
    public bool Enabled { get; set; }

    /// <summary>Header band, primary buttons, active states</summary>
    public string PrimaryColor { get; set; }

    /// <summary>Links, search button, footer band</summary>
    public string PrimaryDarkColor { get; set; }

    /// <summary>Headings and dark promo backgrounds</summary>
    public string HeadingColor { get; set; }

    /// <summary>Cart badge, highlights, deal badges</summary>
    public string AccentColor { get; set; }

    /// <summary>Prices and "in stock" messages</summary>
    public string PriceColor { get; set; }

    /// <summary>Sale prices, errors and alerts</summary>
    public string SaleColor { get; set; }

    /// <summary>Body text</summary>
    public string TextColor { get; set; }

    /// <summary>Soft page background behind sections</summary>
    public string SoftBackgroundColor { get; set; }
}
