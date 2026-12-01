using Nop.Plugin.Widgets.ThemeColors.Services;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Widgets.ThemeColors.Models;

public record ConfigurationModel : BaseNopModel, ISettingsModel
{
    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.ThemeColors.Fields.Enabled")]
    public bool Enabled { get; set; }
    public bool Enabled_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.ThemeColors.Fields.PrimaryColor")]
    public string PrimaryColor { get; set; }
    public bool PrimaryColor_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.ThemeColors.Fields.PrimaryDarkColor")]
    public string PrimaryDarkColor { get; set; }
    public bool PrimaryDarkColor_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.ThemeColors.Fields.HeadingColor")]
    public string HeadingColor { get; set; }
    public bool HeadingColor_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.ThemeColors.Fields.AccentColor")]
    public string AccentColor { get; set; }
    public bool AccentColor_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.ThemeColors.Fields.PriceColor")]
    public string PriceColor { get; set; }
    public bool PriceColor_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.ThemeColors.Fields.SaleColor")]
    public string SaleColor { get; set; }
    public bool SaleColor_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.ThemeColors.Fields.TextColor")]
    public string TextColor { get; set; }
    public bool TextColor_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.ThemeColors.Fields.SoftBackgroundColor")]
    public string SoftBackgroundColor { get; set; }
    public bool SoftBackgroundColor_OverrideForStore { get; set; }

    /// <summary>Ready-made palettes for the preset buttons</summary>
    public IReadOnlyList<ThemePalette.Preset> Presets { get; set; } = [];
}
