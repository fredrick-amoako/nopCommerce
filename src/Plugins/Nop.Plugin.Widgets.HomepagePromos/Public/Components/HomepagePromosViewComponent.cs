using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Widgets.HomepagePromos.Public.Factories;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Widgets.HomepagePromos.Public.Components;

/// <summary>
/// Renders the promo sections placed in a home page widget zone
/// </summary>
public class HomepagePromosViewComponent : NopViewComponent
{
    private readonly PromoModelFactory _promoModelFactory;

    public HomepagePromosViewComponent(PromoModelFactory promoModelFactory)
    {
        _promoModelFactory = promoModelFactory;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var model = await _promoModelFactory.PrepareZoneModelAsync(widgetZone);
        if (model.Blocks.Count == 0 && !model.ShowPreviewRibbon)
            return Content(string.Empty);

        return View($"{HomepagePromosDefaults.PluginPath}/Public/Views/PromoZone.cshtml", model);
    }
}
