using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Http;
using Nop.Plugin.Widgets.HomepagePromos.Public.Models;
using Nop.Plugin.Widgets.HomepagePromos.Services;
using Nop.Services.Catalog;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Widgets.HomepagePromos.Public.Factories;

/// <summary>
/// Prepares flash deal models for the home page banner, the product page and product boxes
/// </summary>
public class FlashDealModelFactory
{
    private readonly IAclService _aclService;
    private readonly ICurrencyService _currencyService;
    private readonly ILocalizationService _localizationService;
    private readonly INopUrlHelper _nopUrlHelper;
    private readonly IPictureService _pictureService;
    private readonly IPriceFormatter _priceFormatter;
    private readonly IProductService _productService;
    private readonly IStoreContext _storeContext;
    private readonly IStoreMappingService _storeMappingService;
    private readonly ITaxService _taxService;
    private readonly IUrlRecordService _urlRecordService;
    private readonly IWorkContext _workContext;
    private readonly FlashDealService _flashDealService;

    public FlashDealModelFactory(IAclService aclService,
        ICurrencyService currencyService,
        ILocalizationService localizationService,
        INopUrlHelper nopUrlHelper,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductService productService,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        ITaxService taxService,
        IUrlRecordService urlRecordService,
        IWorkContext workContext,
        FlashDealService flashDealService)
    {
        _aclService = aclService;
        _currencyService = currencyService;
        _localizationService = localizationService;
        _nopUrlHelper = nopUrlHelper;
        _pictureService = pictureService;
        _priceFormatter = priceFormatter;
        _productService = productService;
        _storeContext = storeContext;
        _storeMappingService = storeMappingService;
        _taxService = taxService;
        _urlRecordService = urlRecordService;
        _workContext = workContext;
        _flashDealService = flashDealService;
    }

    private async Task<string> FormatPriceAsync(Product product, decimal price)
    {
        var (priceWithTax, _) = await _taxService.GetProductPriceAsync(product, price);
        var converted = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(priceWithTax, await _workContext.GetWorkingCurrencyAsync());
        return await _priceFormatter.FormatPriceAsync(converted);
    }

    private async Task<FlashDealModel> PrepareModelAsync(FlashDeal deal, bool includePicture)
    {
        var product = deal.Product;
        var url = await _nopUrlHelper.RouteGenericUrlAsync<Product>(new { SeName = await _urlRecordService.GetSeNameAsync(product) });

        var model = new FlashDealModel
        {
            ProductId = product.Id,
            Name = await _localizationService.GetLocalizedAsync(product, p => p.Name),
            Url = url,
            OldPrice = await FormatPriceAsync(product, product.Price),
            FlashPrice = await FormatPriceAsync(product, deal.FlashPrice),
            PercentOff = product.Price > 0 ? (int)Math.Round((product.Price - deal.FlashPrice) * 100 / product.Price) : 0,
            State = deal.State,
            Eligibility = deal.Eligibility,
            StockQuantity = deal.StockQuantity,
            SecondsRemaining = deal.SecondsRemaining,
            LoginUrl = _nopUrlHelper.RouteUrl(NopRouteNames.General.LOGIN, new { returnUrl = url })
        };

        if (includePicture)
        {
            var picture = (await _pictureService.GetPicturesByProductIdAsync(product.Id, 1)).FirstOrDefault();
            if (picture != null)
                model.ImageUrl = (await _pictureService.GetPictureUrlAsync(picture, 400, showDefaultPicture: false)).Url;
        }

        return model;
    }

    /// <summary>
    /// Prepares the deals of a flash sale section: upcoming and live deals first by start time, sold out ones last
    /// </summary>
    public async Task<List<FlashDealModel>> PrepareSectionDealsAsync(int categoryId, int max)
    {
        var storeId = (await _storeContext.GetCurrentStoreAsync()).Id;

        //showHidden: products whose "available from" date is still ahead are left out of a normal search,
        //but upcoming deals are shown as a teaser. Published, ACL and deal dates are checked below.
        var products = await _productService.SearchProductsAsync(pageSize: 100, categoryIds: [categoryId],
            storeId: storeId, visibleIndividuallyOnly: true, showHidden: true, overridePublished: true);

        var deals = new List<FlashDeal>();
        foreach (var product in products)
        {
            if (!await _aclService.AuthorizeAsync(product) || !await _storeMappingService.AuthorizeAsync(product))
                continue;

            if (await _flashDealService.GetDealAsync(product, categoryId) is FlashDeal deal)
                deals.Add(deal);
        }

        var result = new List<FlashDealModel>();
        foreach (var deal in deals
                     .OrderBy(d => d.State == FlashDealState.SoldOut)
                     .ThenBy(d => d.StartUtc)
                     .ThenBy(d => d.EndUtc)
                     .Take(max))
            result.Add(await PrepareModelAsync(deal, includePicture: true));

        return result;
    }

    /// <summary>
    /// Prepares the deal for one product (product page / product box), or null if it isn't a flash deal
    /// </summary>
    public async Task<FlashDealModel> PrepareProductDealAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        var deal = await _flashDealService.GetDealAsync(product);
        return deal == null ? null : await PrepareModelAsync(deal, includePicture: false);
    }
}
