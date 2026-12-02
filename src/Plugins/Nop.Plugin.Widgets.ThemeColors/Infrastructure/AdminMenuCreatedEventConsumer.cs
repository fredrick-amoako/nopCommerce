using Nop.Services.Cms;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Security;
using Nop.Web.Framework.Events;

namespace Nop.Plugin.Widgets.ThemeColors.Infrastructure;

/// <summary>
/// Adds "Theme colors" under Content management, next to the homepage promotions when they are installed
/// </summary>
public class AdminMenuCreatedEventConsumer : IConsumer<AdminMenuCreatedEvent>
{
    private readonly ILocalizationService _localizationService;
    private readonly IWidgetPluginManager _widgetPluginManager;

    public AdminMenuCreatedEventConsumer(ILocalizationService localizationService,
        IWidgetPluginManager widgetPluginManager)
    {
        _localizationService = localizationService;
        _widgetPluginManager = widgetPluginManager;
    }

    public async Task HandleEventAsync(AdminMenuCreatedEvent eventMessage)
    {
        var plugin = await _widgetPluginManager.LoadPluginBySystemNameAsync(ThemeColorsDefaults.SystemName);
        if (plugin == null || !_widgetPluginManager.IsPluginActive(plugin))
            return;

        var item = new Nop.Web.Framework.Menu.AdminMenuItem
        {
            SystemName = ThemeColorsDefaults.MenuSystemName,
            Title = await _localizationService.GetResourceAsync("Plugins.Widgets.ThemeColors.Menu"),
            PermissionNames = new List<string> { StandardPermission.Configuration.MANAGE_WIDGETS },
            Url = eventMessage.GetMenuItemUrl("ThemeColors", "Configure"),
            IconClass = "far fa-dot-circle"
        };

        if (!eventMessage.RootMenuItem.InsertAfter("Homepage promotions", item))
            eventMessage.RootMenuItem.InsertAfter("Topics", item);
    }
}
