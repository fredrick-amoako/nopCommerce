using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Widgets.ThemeColors.Models;
using Nop.Plugin.Widgets.ThemeColors.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Widgets.ThemeColors.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class ThemeColorsController : BasePluginController
{
    #region Fields

    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly ISettingService _settingService;
    private readonly IStoreContext _storeContext;

    #endregion

    #region Ctor

    public ThemeColorsController(ILocalizationService localizationService,
        INotificationService notificationService,
        ISettingService settingService,
        IStoreContext storeContext)
    {
        _localizationService = localizationService;
        _notificationService = notificationService;
        _settingService = settingService;
        _storeContext = storeContext;
    }

    #endregion

    #region Utilities

    private static readonly Expression<Func<ThemeColorsSettings, string>>[] _colorProperties =
    [
        x => x.PrimaryColor,
        x => x.PrimaryDarkColor,
        x => x.HeadingColor,
        x => x.AccentColor,
        x => x.PriceColor,
        x => x.SaleColor,
        x => x.TextColor,
        x => x.SoftBackgroundColor
    ];

    private async Task<ConfigurationModel> PrepareModelAsync(ConfigurationModel model = null)
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<ThemeColorsSettings>(storeScope);

        //on a failed post keep what was typed; otherwise show the saved values
        model ??= new ConfigurationModel
        {
            Enabled = settings.Enabled,
            PrimaryColor = settings.PrimaryColor,
            PrimaryDarkColor = settings.PrimaryDarkColor,
            HeadingColor = settings.HeadingColor,
            AccentColor = settings.AccentColor,
            PriceColor = settings.PriceColor,
            SaleColor = settings.SaleColor,
            TextColor = settings.TextColor,
            SoftBackgroundColor = settings.SoftBackgroundColor
        };

        model.ActiveStoreScopeConfiguration = storeScope;
        model.Presets = ThemePalette.Presets;

        if (storeScope > 0)
        {
            model.Enabled_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.Enabled, storeScope);
            model.PrimaryColor_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.PrimaryColor, storeScope);
            model.PrimaryDarkColor_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.PrimaryDarkColor, storeScope);
            model.HeadingColor_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.HeadingColor, storeScope);
            model.AccentColor_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.AccentColor, storeScope);
            model.PriceColor_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.PriceColor, storeScope);
            model.SaleColor_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.SaleColor, storeScope);
            model.TextColor_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.TextColor, storeScope);
            model.SoftBackgroundColor_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.SoftBackgroundColor, storeScope);
        }

        return model;
    }

    #endregion

    #region Methods

    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> Configure()
    {
        return View(ThemeColorsDefaults.ViewPath + "Configure.cshtml", await PrepareModelAsync());
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        if (!ModelState.IsValid)
            return View(ThemeColorsDefaults.ViewPath + "Configure.cshtml", await PrepareModelAsync(model));

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<ThemeColorsSettings>(storeScope);

        settings.Enabled = model.Enabled;
        settings.PrimaryColor = ThemePalette.Normalize(model.PrimaryColor);
        settings.PrimaryDarkColor = ThemePalette.Normalize(model.PrimaryDarkColor);
        settings.HeadingColor = ThemePalette.Normalize(model.HeadingColor);
        settings.AccentColor = ThemePalette.Normalize(model.AccentColor);
        settings.PriceColor = ThemePalette.Normalize(model.PriceColor);
        settings.SaleColor = ThemePalette.Normalize(model.SaleColor);
        settings.TextColor = ThemePalette.Normalize(model.TextColor);
        settings.SoftBackgroundColor = ThemePalette.Normalize(model.SoftBackgroundColor);

        var overrides = new[]
        {
            model.PrimaryColor_OverrideForStore,
            model.PrimaryDarkColor_OverrideForStore,
            model.HeadingColor_OverrideForStore,
            model.AccentColor_OverrideForStore,
            model.PriceColor_OverrideForStore,
            model.SaleColor_OverrideForStore,
            model.TextColor_OverrideForStore,
            model.SoftBackgroundColor_OverrideForStore
        };

        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.Enabled, model.Enabled_OverrideForStore, storeScope, false);
        for (var i = 0; i < _colorProperties.Length; i++)
            await _settingService.SaveSettingOverridablePerStoreAsync(settings, _colorProperties[i], overrides[i], storeScope, false);

        await _settingService.ClearCacheAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return RedirectToAction(nameof(Configure));
    }

    #endregion
}
