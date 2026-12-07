using Nop.Core.Domain.Cms;
using Nop.Plugin.Widgets.HomepagePromos.Public.Components;
using Nop.Plugin.Widgets.HomepagePromos.Services;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Plugins;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Widgets.HomepagePromos;

/// <summary>
/// Represents the Homepage promotions plugin
/// </summary>
public class HomepagePromosPlugin : BasePlugin, IWidgetPlugin
{
    #region Fields

    private readonly INopUrlHelper _nopUrlHelper;
    private readonly ISettingService _settingService;
    private readonly PromoInstallationService _installationService;
    private readonly WidgetSettings _widgetSettings;

    #endregion

    #region Ctor

    public HomepagePromosPlugin(INopUrlHelper nopUrlHelper,
        ISettingService settingService,
        PromoInstallationService installationService,
        WidgetSettings widgetSettings)
    {
        _nopUrlHelper = nopUrlHelper;
        _settingService = settingService;
        _installationService = installationService;
        _widgetSettings = widgetSettings;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets a configuration page URL
    /// </summary>
    public override string GetConfigurationPageUrl() =>
        _nopUrlHelper.RouteUrl(HomepagePromosDefaults.Routes.ConfigurationRouteName);

    /// <summary>
    /// Install the plugin
    /// </summary>
    public override async Task InstallAsync()
    {
        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(HomepagePromosDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(HomepagePromosDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await _installationService.InstallRequiredDataAsync();
        await base.InstallAsync();
    }

    /// <summary>
    /// Update the plugin (schema changes run as migrations before this)
    /// </summary>
    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await _installationService.InstallLocalesAsync();
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    /// <summary>
    /// Uninstall the plugin
    /// </summary>
    public override async Task UninstallAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Contains(HomepagePromosDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Remove(HomepagePromosDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await _installationService.UninstallRequiredDataAsync();
        await base.UninstallAsync();
    }

    /// <summary>
    /// Gets widget zones where this widget should be rendered
    /// </summary>
    public Task<IList<string>> GetWidgetZonesAsync() =>
        Task.FromResult<IList<string>>(HomepagePromosDefaults.WidgetZones
            .Append(HomepagePromosDefaults.FlashDealProductZone)
            .Append(HomepagePromosDefaults.FlashDealProductBoxZone)
            .ToList());

    /// <summary>
    /// Gets a type of a view component for displaying widget
    /// </summary>
    public Type GetWidgetViewComponent(string widgetZone) =>
        widgetZone == HomepagePromosDefaults.FlashDealProductZone || widgetZone == HomepagePromosDefaults.FlashDealProductBoxZone
            ? typeof(FlashDealViewComponent)
            : typeof(HomepagePromosViewComponent);

    #endregion

    #region Properties

    /// <summary>
    /// Gets a value indicating whether to hide this plugin on the widget list page in the admin area
    /// </summary>
    public bool HideInWidgetList => false;

    #endregion
}
