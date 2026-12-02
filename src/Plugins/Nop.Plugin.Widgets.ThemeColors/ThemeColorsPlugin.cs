using Nop.Core.Domain.Cms;
using Nop.Plugin.Widgets.ThemeColors.Components;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Web.Framework.Infrastructure;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Widgets.ThemeColors;

/// <summary>
/// Lets staff change the storefront colors from the admin area
/// </summary>
public class ThemeColorsPlugin : BasePlugin, IWidgetPlugin
{
    private readonly ILocalizationService _localizationService;
    private readonly INopUrlHelper _nopUrlHelper;
    private readonly ISettingService _settingService;
    private readonly WidgetSettings _widgetSettings;

    public ThemeColorsPlugin(ILocalizationService localizationService,
        INopUrlHelper nopUrlHelper,
        ISettingService settingService,
        WidgetSettings widgetSettings)
    {
        _localizationService = localizationService;
        _nopUrlHelper = nopUrlHelper;
        _settingService = settingService;
        _widgetSettings = widgetSettings;
    }

    public bool HideInWidgetList => false;

    public Task<IList<string>> GetWidgetZonesAsync() =>
        Task.FromResult<IList<string>>([PublicWidgetZones.HeadHtmlTag]);

    public Type GetWidgetViewComponent(string widgetZone) => typeof(ThemeColorsViewComponent);

    public override string GetConfigurationPageUrl() =>
        _nopUrlHelper.RouteUrl(ThemeColorsDefaults.ConfigurationRouteName);

    public override async Task InstallAsync()
    {
        //start from the theme's own palette, switched off, so installing changes nothing on the storefront
        var defaults = Services.ThemePalette.Default.Colors;
        await _settingService.SaveSettingAsync(new ThemeColorsSettings
        {
            Enabled = false,
            PrimaryColor = defaults[nameof(ThemeColorsSettings.PrimaryColor)],
            PrimaryDarkColor = defaults[nameof(ThemeColorsSettings.PrimaryDarkColor)],
            HeadingColor = defaults[nameof(ThemeColorsSettings.HeadingColor)],
            AccentColor = defaults[nameof(ThemeColorsSettings.AccentColor)],
            PriceColor = defaults[nameof(ThemeColorsSettings.PriceColor)],
            SaleColor = defaults[nameof(ThemeColorsSettings.SaleColor)],
            TextColor = defaults[nameof(ThemeColorsSettings.TextColor)],
            SoftBackgroundColor = defaults[nameof(ThemeColorsSettings.SoftBackgroundColor)]
        });

        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(ThemeColorsDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(ThemeColorsDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Widgets.ThemeColors.Menu"] = "Theme colors",
            ["Plugins.Widgets.ThemeColors.Instructions"] = "Pick the storefront colors. Lighter and darker shades (hover states, tinted backgrounds, borders) are worked out from these automatically. Changes go live as soon as you save.",
            ["Plugins.Widgets.ThemeColors.Presets"] = "Start from a palette",
            ["Plugins.Widgets.ThemeColors.Presets.Hint"] = "Fills in all the colors below. Nothing changes on the storefront until you save.",
            ["Plugins.Widgets.ThemeColors.Preview"] = "Preview",
            ["Plugins.Widgets.ThemeColors.Preview.Search"] = "Search everything",
            ["Plugins.Widgets.ThemeColors.Preview.Heading"] = "Deals of the week",
            ["Plugins.Widgets.ThemeColors.Preview.Body"] = "Body text looks like this, with a link to more details.",
            ["Plugins.Widgets.ThemeColors.Preview.Link"] = "View all",
            ["Plugins.Widgets.ThemeColors.Preview.Add"] = "+ Add",
            ["Plugins.Widgets.ThemeColors.Preview.Badge"] = "Deal",
            ["Plugins.Widgets.ThemeColors.Preview.Footer"] = "Footer links",
            ["Plugins.Widgets.ThemeColors.Contrast.Warning"] = "Hard to read:",
            ["Plugins.Widgets.ThemeColors.Contrast.OnPrimary"] = "white text on the primary color",
            ["Plugins.Widgets.ThemeColors.Contrast.OnPrimaryDark"] = "white text on the dark primary color",
            ["Plugins.Widgets.ThemeColors.Contrast.OnAccent"] = "text on the accent color",
            ["Plugins.Widgets.ThemeColors.Contrast.Text"] = "body text on white",
            ["Plugins.Widgets.ThemeColors.Contrast.Price"] = "price on white",
            ["Plugins.Widgets.ThemeColors.Contrast.Ok"] = "All text colors are readable (contrast 4.5:1 or better).",
            ["Plugins.Widgets.ThemeColors.Fields.Enabled"] = "Use these colors",
            ["Plugins.Widgets.ThemeColors.Fields.Enabled.Hint"] = "When unticked, the storefront uses the theme's built-in colors.",
            ["Plugins.Widgets.ThemeColors.Fields.PrimaryColor"] = "Primary",
            ["Plugins.Widgets.ThemeColors.Fields.PrimaryColor.Hint"] = "Header band, main buttons and selected states. White text sits on it, so choose a fairly dark color.",
            ["Plugins.Widgets.ThemeColors.Fields.PrimaryDarkColor"] = "Primary, dark",
            ["Plugins.Widgets.ThemeColors.Fields.PrimaryDarkColor.Hint"] = "Links, the search button and the footer band.",
            ["Plugins.Widgets.ThemeColors.Fields.HeadingColor"] = "Headings",
            ["Plugins.Widgets.ThemeColors.Fields.HeadingColor.Hint"] = "Section headings, menu text on hover and dark promotion backgrounds.",
            ["Plugins.Widgets.ThemeColors.Fields.AccentColor"] = "Accent",
            ["Plugins.Widgets.ThemeColors.Fields.AccentColor.Hint"] = "Cart count badge, highlights and deal badges. Dark text sits on it, so choose a light, bright color.",
            ["Plugins.Widgets.ThemeColors.Fields.PriceColor"] = "Prices",
            ["Plugins.Widgets.ThemeColors.Fields.PriceColor.Hint"] = "Product prices and \"in stock\" messages.",
            ["Plugins.Widgets.ThemeColors.Fields.SaleColor"] = "Sale and alerts",
            ["Plugins.Widgets.ThemeColors.Fields.SaleColor.Hint"] = "Sale badges, errors and warnings.",
            ["Plugins.Widgets.ThemeColors.Fields.TextColor"] = "Text",
            ["Plugins.Widgets.ThemeColors.Fields.TextColor.Hint"] = "Body text and product names.",
            ["Plugins.Widgets.ThemeColors.Fields.SoftBackgroundColor"] = "Soft background",
            ["Plugins.Widgets.ThemeColors.Fields.SoftBackgroundColor.Hint"] = "Light background behind some sections and panels.",
            ["Plugins.Widgets.ThemeColors.Fields.Color.Invalid"] = "Enter a color as #rrggbb, for example #0053e2."
        });

        await base.InstallAsync();
    }

    public override async Task UninstallAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Contains(ThemeColorsDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Remove(ThemeColorsDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await _settingService.DeleteSettingAsync<ThemeColorsSettings>();
        await _localizationService.DeleteLocaleResourcesAsync(ThemeColorsDefaults.LocalePrefix);

        await base.UninstallAsync();
    }
}
