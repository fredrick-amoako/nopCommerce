using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Nop.Core;
using Nop.Plugin.Widgets.ThemeColors.Services;
using Nop.Services.Configuration;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Widgets.ThemeColors.Components;

/// <summary>
/// Writes the store's color overrides into the page head, after the theme stylesheets
/// </summary>
public class ThemeColorsViewComponent : NopViewComponent
{
    private readonly ISettingService _settingService;
    private readonly IStoreContext _storeContext;

    public ThemeColorsViewComponent(ISettingService settingService, IStoreContext storeContext)
    {
        _settingService = settingService;
        _storeContext = storeContext;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var settings = await _settingService.LoadSettingAsync<ThemeColorsSettings>(store.Id);

        //every value is checked against #rrggbb in BuildCss, so nothing user-typed reaches the page unvalidated
        var css = ThemePalette.BuildCss(settings);
        if (css is null)
            return Content(string.Empty);

        return new HtmlContentViewComponentResult(new HtmlString($"<style id=\"theme-colors\">{css}</style>"));
    }
}
