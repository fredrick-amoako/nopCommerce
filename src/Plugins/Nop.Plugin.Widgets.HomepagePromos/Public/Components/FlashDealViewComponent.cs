using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Widgets.HomepagePromos.Public.Factories;
using Nop.Web.Framework.Components;
using Nop.Web.Models.Catalog;

namespace Nop.Plugin.Widgets.HomepagePromos.Public.Components;

/// <summary>
/// Shows a flash deal's countdown and stock on its product page, and a badge on its product box
/// </summary>
public class FlashDealViewComponent : NopViewComponent
{
    private readonly FlashDealModelFactory _flashDealModelFactory;

    public FlashDealViewComponent(FlashDealModelFactory flashDealModelFactory)
    {
        _flashDealModelFactory = flashDealModelFactory;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var (productId, view) = additionalData switch
        {
            ProductDetailsModel details when widgetZone == HomepagePromosDefaults.FlashDealProductZone => (details.Id, "_FlashDealProduct.cshtml"),
            ProductOverviewModel overview when widgetZone == HomepagePromosDefaults.FlashDealProductBoxZone => (overview.Id, "_FlashDealBadge.cshtml"),
            _ => (0, null)
        };
        if (productId == 0)
            return Content(string.Empty);

        var model = await _flashDealModelFactory.PrepareProductDealAsync(productId);
        if (model == null)
            return Content(string.Empty);

        return View($"{HomepagePromosDefaults.PluginPath}/Public/Views/{view}", model);
    }
}
