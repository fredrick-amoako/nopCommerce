using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Widgets.HomepagePromos.Public.Factories;
using Nop.Plugin.Widgets.HomepagePromos.Public.Models;
using Nop.Services.Logging;
using Nop.Web.Framework.Components;
using Nop.Web.Models.Catalog;

namespace Nop.Plugin.Widgets.HomepagePromos.Public.Components;

/// <summary>
/// Shows a flash deal's countdown and stock on its product page, and a badge on its product box
/// </summary>
public class FlashDealViewComponent : NopViewComponent
{
    private readonly FlashDealModelFactory _flashDealModelFactory;
    private readonly ILogger _logger;

    public FlashDealViewComponent(FlashDealModelFactory flashDealModelFactory, ILogger logger)
    {
        _flashDealModelFactory = flashDealModelFactory;
        _logger = logger;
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

        //this runs on every product page and product card: a problem working out a deal must never break those pages
        FlashDealModel model;
        try
        {
            model = await _flashDealModelFactory.PrepareProductDealAsync(productId);
        }
        catch (Exception ex)
        {
            await _logger.ErrorAsync($"Homepage promotions: couldn't prepare the flash deal for product {productId}", ex);
            return Content(string.Empty);
        }
        if (model == null)
            return Content(string.Empty);

        return View($"{HomepagePromosDefaults.PluginPath}/Public/Views/{view}", model);
    }
}
