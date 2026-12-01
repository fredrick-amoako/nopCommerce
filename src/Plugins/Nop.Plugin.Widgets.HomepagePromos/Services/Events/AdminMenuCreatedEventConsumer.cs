using Nop.Services.Cms;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Web.Framework.Events;

namespace Nop.Plugin.Widgets.HomepagePromos.Services.Events;

/// <summary>
/// Adds the "Homepage promotions" item under Content management in the admin menu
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
        //the plugin is returned only once fully installed; the event can fire before that
        var plugin = await _widgetPluginManager.LoadPluginBySystemNameAsync(HomepagePromosDefaults.SystemName);
        if (plugin == null || !_widgetPluginManager.IsPluginActive(plugin))
            return;

        eventMessage.RootMenuItem.InsertAfter("Topics", new()
        {
            SystemName = HomepagePromosDefaults.MenuSystemName,
            Title = await _localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos"),
            PermissionNames = new List<string> { HomepagePromosDefaults.Permissions.VIEW },
            Url = eventMessage.GetMenuItemUrl("HomepagePromosAdmin", "List"),
            IconClass = "far fa-dot-circle"
        });
    }
}
