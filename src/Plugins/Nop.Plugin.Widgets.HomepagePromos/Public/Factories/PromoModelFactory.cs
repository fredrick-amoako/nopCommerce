using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Plugin.Widgets.HomepagePromos.Domain;
using Nop.Plugin.Widgets.HomepagePromos.Public.Models;
using Nop.Plugin.Widgets.HomepagePromos.Services;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Stores;
using Nop.Web.Factories;
using Nop.Web.Framework.Infrastructure;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Widgets.HomepagePromos.Public.Factories;

/// <summary>
/// Prepares the storefront promo models from the published layout (or the draft, for admins previewing)
/// </summary>
public class PromoModelFactory
{
    #region Fields

    private readonly CatalogSettings _catalogSettings;
    private readonly HomepagePromosSettings _settings;
    private readonly IAclService _aclService;
    private readonly ICategoryService _categoryService;
    private readonly ICustomerService _customerService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILocalizationService _localizationService;
    private readonly ILogger _logger;
    private readonly INopUrlHelper _nopUrlHelper;
    private readonly IPermissionService _permissionService;
    private readonly IPictureService _pictureService;
    private readonly IPriceCalculationService _priceCalculationService;
    private readonly IProductModelFactory _productModelFactory;
    private readonly IProductReviewService _productReviewService;
    private readonly IProductService _productService;
    private readonly IStoreContext _storeContext;
    private readonly IStoreMappingService _storeMappingService;
    private readonly IUrlRecordService _urlRecordService;
    private readonly IWorkContext _workContext;
    private readonly PromoPublishingService _publishingService;
    private readonly FlashDealModelFactory _flashDealModelFactory;

    private readonly Dictionary<int, Category> _categoryCache = new();

    #endregion

    #region Ctor

    public PromoModelFactory(CatalogSettings catalogSettings,
        HomepagePromosSettings settings,
        IAclService aclService,
        ICategoryService categoryService,
        ICustomerService customerService,
        IDateTimeHelper dateTimeHelper,
        IHttpContextAccessor httpContextAccessor,
        ILocalizationService localizationService,
        ILogger logger,
        INopUrlHelper nopUrlHelper,
        IPermissionService permissionService,
        IPictureService pictureService,
        IPriceCalculationService priceCalculationService,
        IProductModelFactory productModelFactory,
        IProductReviewService productReviewService,
        IProductService productService,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        IUrlRecordService urlRecordService,
        IWorkContext workContext,
        PromoPublishingService publishingService,
        FlashDealModelFactory flashDealModelFactory)
    {
        _catalogSettings = catalogSettings;
        _settings = settings;
        _aclService = aclService;
        _categoryService = categoryService;
        _customerService = customerService;
        _dateTimeHelper = dateTimeHelper;
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _logger = logger;
        _nopUrlHelper = nopUrlHelper;
        _permissionService = permissionService;
        _pictureService = pictureService;
        _priceCalculationService = priceCalculationService;
        _productModelFactory = productModelFactory;
        _productReviewService = productReviewService;
        _productService = productService;
        _storeContext = storeContext;
        _storeMappingService = storeMappingService;
        _urlRecordService = urlRecordService;
        _workContext = workContext;
        _publishingService = publishingService;
        _flashDealModelFactory = flashDealModelFactory;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Whether a discount (on the product, its categories or its manufacturer) lowers its price for the
    /// current customer right now; the discount's start/end dates and requirements are checked by the price calculation
    /// </summary>
    private async Task<bool> HasActiveDiscountAsync(Product product)
    {
        var (priceWithoutDiscounts, finalPrice, _, _) = await _priceCalculationService.GetFinalPriceAsync(product,
            await _workContext.GetCurrentCustomerAsync(), await _storeContext.GetCurrentStoreAsync());

        return finalPrice < priceWithoutDiscounts;
    }

    /// <summary>
    /// Admins can add ?promopreview=draft to the home page URL to see unpublished changes
    /// </summary>
    private async Task<bool> IsPreviewRequestAsync()
    {
        var query = _httpContextAccessor.HttpContext?.Request.Query[HomepagePromosDefaults.PreviewQueryParameter];
        return string.Equals(query, "draft", StringComparison.OrdinalIgnoreCase)
            && await _permissionService.AuthorizeAsync(HomepagePromosDefaults.Permissions.VIEW);
    }

    /// <summary>
    /// Returns the category if it exists and the current customer may see it
    /// </summary>
    private async Task<Category> GetVisibleCategoryAsync(int categoryId)
    {
        if (categoryId == 0)
            return null;
        if (_categoryCache.TryGetValue(categoryId, out var cached))
            return cached;

        var category = await _categoryService.GetCategoryByIdAsync(categoryId);
        if (category == null || category.Deleted || !category.Published
            || !await _aclService.AuthorizeAsync(category)
            || !await _storeMappingService.AuthorizeAsync(category))
            category = null;

        return _categoryCache[categoryId] = category;
    }

    /// <summary>
    /// Allows only site-relative paths and http(s) links, so a link typed in the admin area
    /// can't run script (e.g. "javascript:")
    /// </summary>
    private static string SafeUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;
        url = url.Trim();
        if (url.StartsWith('/') && !url.StartsWith("//"))
            return url;
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri.ToString()
            : null;
    }

    private async Task<string> CategoryUrlAsync(Category category) =>
        await _nopUrlHelper.RouteGenericUrlAsync<Category>(new { SeName = await _urlRecordService.GetSeNameAsync(category) });

    private async Task<PromoCardModel> PrepareCardAsync(PromoLayout.Item item, int pictureSize)
    {
        var category = await GetVisibleCategoryAsync(item.CategoryId);

        //a card whose only link is a hidden category is dropped
        var url = SafeUrl(item.Url) ?? (category != null ? await CategoryUrlAsync(category) : null);
        if (url == null)
            return null;

        var pictureId = item.PictureId > 0 ? item.PictureId : category?.PictureId ?? 0;
        //a picture that covers the card is shown much larger than a framed one, so ask for a sharper copy
        var fills = item.PictureFillsCard && pictureId > 0;
        var imageUrl = pictureId > 0 ? await _pictureService.GetPictureUrlAsync(pictureId, fills ? HomepagePromosDefaults.FillPictureSize : pictureSize, showDefaultPicture: false) : null;

        return new PromoCardModel
        {
            Eyebrow = item.Eyebrow,
            Title = item.Title,
            Text = item.Text,
            CtaText = item.CtaText,
            Url = url,
            ImageUrl = string.IsNullOrEmpty(imageUrl) ? null : imageUrl,
            ThemeClass = $"ac-theme-{(HomepagePromosDefaults.Themes.Contains(item.Theme) ? item.Theme : "light")}",
            BadgePrefix = item.BadgePrefix,
            BadgeValue = item.BadgeValue,
            BadgeSuffix = item.BadgeSuffix,
            Label = item.Label,
            IsLarge = item.IsLarge,
            PictureFillsCard = fills && !string.IsNullOrEmpty(imageUrl)
        };
    }

    /// <summary>
    /// Prepares one main banner slide. The image is required; the link is optional.
    /// </summary>
    private async Task<PromoCardModel> PrepareBannerSlideAsync(PromoLayout.Item item)
    {
        //full size: banners are designed at their final width
        var imageUrl = item.PictureId > 0 ? await _pictureService.GetPictureUrlAsync(item.PictureId, 0, showDefaultPicture: false) : null;
        if (string.IsNullOrEmpty(imageUrl))
            return null;

        var mobileUrl = item.MobilePictureId > 0 ? await _pictureService.GetPictureUrlAsync(item.MobilePictureId, 0, showDefaultPicture: false) : null;

        //a hidden category simply leaves the banner unlinked
        var category = await GetVisibleCategoryAsync(item.CategoryId);
        var url = SafeUrl(item.Url) ?? (category != null ? await CategoryUrlAsync(category) : null);

        return new PromoCardModel
        {
            Title = item.Title,
            Url = url,
            ImageUrl = imageUrl,
            MobileImageUrl = string.IsNullOrEmpty(mobileUrl) ? null : mobileUrl
        };
    }

    /// <summary>
    /// Prepares the newest approved 4 and 5 star reviews of products the current customer may see
    /// </summary>
    private async Task<List<PromoReviewModel>> PrepareReviewsAsync(int storeId, int max)
    {
        var reviews = await _productReviewService.GetAllProductReviewsAsync(approved: true,
            storeId: _catalogSettings.ShowProductReviewsPerStore ? storeId : 0);

        var result = new List<PromoReviewModel>();
        foreach (var review in reviews
                     .Where(r => r.Rating >= HomepagePromosDefaults.MinimumReviewRating && !string.IsNullOrWhiteSpace(r.ReviewText))
                     .OrderByDescending(r => r.CreatedOnUtc))
        {
            if (result.Count >= max)
                break;

            var product = await _productService.GetProductByIdAsync(review.ProductId);
            if (product == null || product.Deleted || !product.Published
                || !await _aclService.AuthorizeAsync(product)
                || !await _storeMappingService.AuthorizeAsync(product))
                continue;

            var customer = await _customerService.GetCustomerByIdAsync(review.CustomerId);
            var createdOn = await _dateTimeHelper.ConvertToUserTimeAsync(review.CreatedOnUtc, DateTimeKind.Utc);

            result.Add(new PromoReviewModel
            {
                Rating = review.Rating,
                Title = review.Title,
                Text = review.ReviewText,
                CustomerName = customer != null ? await _customerService.FormatUsernameAsync(customer) : null,
                Date = createdOn.ToString("d MMM yyyy"),
                ProductName = await _localizationService.GetLocalizedAsync(product, p => p.Name),
                ProductUrl = await _nopUrlHelper.RouteGenericUrlAsync<Product>(new { SeName = await _urlRecordService.GetSeNameAsync(product) })
            });
        }

        return result;
    }

    private async Task<PromoBlockModel> PrepareBlockAsync(PromoLayout.Section section, int storeId)
    {
        var block = new PromoBlockModel
        {
            Id = section.Id,
            SectionType = section.SectionType,
            Title = section.Title,
            Subtitle = section.Subtitle,
            ViewAllUrl = SafeUrl(section.ViewAllUrl)
        };
        var max = Math.Clamp(section.MaxProducts, 1, 50);

        switch (section.SectionType)
        {
            case PromoSectionType.DealShelf:
                //deals are products with a crossed-out old price above the current price,
                //or with a product discount (Promotions > Discounts) that is active right now
                var candidates = await _productService.SearchProductsAsync(pageSize: 200, storeId: storeId,
                    visibleIndividuallyOnly: true, orderBy: ProductSortingEnum.CreatedOn);
                var deals = new List<Product>();
                foreach (var product in candidates)
                {
                    if (deals.Count >= max)
                        break;
                    if (product.OldPrice > product.Price || await HasActiveDiscountAsync(product))
                        deals.Add(product);
                }
                block.Products = (await _productModelFactory.PrepareProductOverviewModelsAsync(deals)).ToList();
                return block.Products.Any() ? block : null;

            case PromoSectionType.CategoryShelf:
                var category = await GetVisibleCategoryAsync(section.CategoryId);
                if (category == null)
                    return null;
                var products = await _productService.SearchProductsAsync(pageSize: max,
                    categoryIds: [category.Id], storeId: storeId, visibleIndividuallyOnly: true);
                block.Products = (await _productModelFactory.PrepareProductOverviewModelsAsync(products)).ToList();
                block.Title = string.IsNullOrWhiteSpace(block.Title)
                    ? await _localizationService.GetLocalizedAsync(category, c => c.Name)
                    : block.Title;
                block.ViewAllUrl = await CategoryUrlAsync(category);
                return block.Products.Any() ? block : null;

            case PromoSectionType.FlashSale:
                //the category only groups the deals, so it can be unpublished or left out of menus
                if (section.CategoryId == 0)
                    return null;
                try
                {
                    block.FlashDeals = await _flashDealModelFactory.PrepareSectionDealsAsync(section.CategoryId, max);
                }
                catch (Exception ex)
                {
                    //leave the section out rather than break the home page
                    await _logger.ErrorAsync($"Homepage promotions: couldn't prepare flash sale section {section.Id}", ex);
                    return null;
                }
                return block.FlashDeals.Any() ? block : null;

            case PromoSectionType.CustomerReviews:
                //hidden until there are reviews to show
                block.Reviews = await PrepareReviewsAsync(storeId, max);
                return block.Reviews.Any() ? block : null;

            case PromoSectionType.MainBanner:
                foreach (var item in section.Items)
                {
                    if (await PrepareBannerSlideAsync(item) is PromoCardModel slide)
                        block.Cards.Add(slide);
                }
                return block.Cards.Any() ? block : null;

            default:
                var size = section.SectionType == PromoSectionType.HeroCarousel ? 600 : 400;
                foreach (var item in section.Items)
                {
                    var card = await PrepareCardAsync(item, item.IsLarge ? 600 : size);
                    if (card != null)
                        block.Cards.Add(card);
                }
                return block.Cards.Any() ? block : null;
        }
    }

    #endregion

    #region Methods

    /// <summary>
    /// Prepares the promo blocks for a widget zone
    /// </summary>
    public async Task<PromoZoneModel> PrepareZoneModelAsync(string widgetZone)
    {
        var isPreview = await IsPreviewRequestAsync();
        var layout = isPreview ? await _publishingService.BuildDraftLayoutAsync() : await _publishingService.GetLiveLayoutAsync();
        var storeId = (await _storeContext.GetCurrentStoreAsync()).Id;
        var utcNow = DateTime.UtcNow;

        var model = new PromoZoneModel
        {
            IsPreview = isPreview,
            ShowPreviewRibbon = isPreview && widgetZone == PublicWidgetZones.HomepageTop
        };

        foreach (var section in layout.Sections
                     .Where(s => s.WidgetZone == widgetZone && s.IsVisible(storeId, utcNow))
                     .OrderBy(s => s.DisplayOrder))
        {
            if (await PrepareBlockAsync(section, storeId) is PromoBlockModel block)
                model.Blocks.Add(block);
        }

        //with no main banner or hero showing, the stock slider stays so the top of the page isn't empty
        model.HideDefaultSlider = _settings.HideDefaultSlider
            && model.Blocks.Any(b => b.SectionType is PromoSectionType.MainBanner or PromoSectionType.HeroCarousel);

        return model;
    }

    #endregion
}
