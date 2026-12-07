using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Discounts;
using Nop.Plugin.Widgets.HomepagePromos.Domain;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Discounts;

namespace Nop.Plugin.Widgets.HomepagePromos.Services;

/// <summary>
/// Works out flash deals. A flash deal is a product in the category of a published flash sale section
/// that has an active "Assigned to products" discount with an end date. Its timer runs from the later of the
/// discount start and the product's "available from" date to the discount end; stock is the product's own.
/// Everything else (one claim per customer, registered customers only) is the discount's own limitation and
/// requirements, which nopCommerce enforces at checkout.
/// </summary>
public class FlashDealService
{
    private readonly ICategoryService _categoryService;
    private readonly ICustomerService _customerService;
    private readonly IDiscountService _discountService;
    private readonly IProductService _productService;
    private readonly IStoreContext _storeContext;
    private readonly IWorkContext _workContext;
    private readonly PromoPublishingService _publishingService;

    //per request: the product box asks for every product on a page
    private HashSet<int> _flashCategoryIds;
    private readonly Dictionary<int, FlashDeal> _dealCache = new();

    public FlashDealService(ICategoryService categoryService,
        ICustomerService customerService,
        IDiscountService discountService,
        IProductService productService,
        IStoreContext storeContext,
        IWorkContext workContext,
        PromoPublishingService publishingService)
    {
        _categoryService = categoryService;
        _customerService = customerService;
        _discountService = discountService;
        _productService = productService;
        _storeContext = storeContext;
        _workContext = workContext;
        _publishingService = publishingService;
    }

    /// <summary>
    /// Categories of the flash sale sections that are live in the current store
    /// </summary>
    private async Task<HashSet<int>> GetFlashCategoryIdsAsync()
    {
        if (_flashCategoryIds != null)
            return _flashCategoryIds;

        var layout = await _publishingService.GetLiveLayoutAsync();
        var storeId = (await _storeContext.GetCurrentStoreAsync()).Id;
        var utcNow = DateTime.UtcNow;

        return _flashCategoryIds = layout.Sections
            .Where(s => s.SectionType == PromoSectionType.FlashSale && s.CategoryId > 0 && s.IsVisible(storeId, utcNow))
            .Select(s => s.CategoryId)
            .ToHashSet();
    }

    /// <summary>
    /// The deal discount: the active product discount with the soonest end date that hasn't passed
    /// </summary>
    private async Task<Discount> GetDealDiscountAsync(Product product, DateTime utcNow)
    {
        var discounts = await _discountService.GetAppliedDiscountsAsync(product);
        return discounts
            .Where(d => d.IsActive && d.DiscountType == DiscountType.AssignedToSkus && !d.RequiresCouponCode
                && d.EndDateUtc.HasValue && d.EndDateUtc.Value > utcNow)
            .OrderBy(d => d.EndDateUtc)
            .FirstOrDefault();
    }

    /// <summary>
    /// Gets the flash deal for a product, or null if the product isn't one right now
    /// (not in a live flash sale category, no dated discount, or the deal has ended)
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="flashCategoryId">Category of the section asking; 0 to accept any flash sale category</param>
    public async Task<FlashDeal> GetDealAsync(Product product, int flashCategoryId = 0)
    {
        if (product == null || product.Deleted || !product.Published)
            return null;
        if (flashCategoryId == 0 && _dealCache.TryGetValue(product.Id, out var cached))
            return cached;

        var deal = await PrepareDealAsync(product, flashCategoryId);
        if (flashCategoryId == 0)
            _dealCache[product.Id] = deal;

        return deal;
    }

    private async Task<FlashDeal> PrepareDealAsync(Product product, int flashCategoryId)
    {
        if (flashCategoryId == 0)
        {
            var flashCategoryIds = await GetFlashCategoryIdsAsync();
            if (flashCategoryIds.Count == 0)
                return null;

            var productCategories = await _categoryService.GetProductCategoriesByProductIdAsync(product.Id, showHidden: true);
            if (!productCategories.Any(pc => flashCategoryIds.Contains(pc.CategoryId)))
                return null;
        }

        var utcNow = DateTime.UtcNow;
        var discount = await GetDealDiscountAsync(product, utcNow);
        if (discount == null)
            return null;

        var startUtc = new[] { discount.StartDateUtc, product.AvailableStartDateTimeUtc }.Max() ?? utcNow;
        var endUtc = discount.EndDateUtc!.Value;
        if (product.AvailableEndDateTimeUtc.HasValue && product.AvailableEndDateTimeUtc.Value < endUtc)
            endUtc = product.AvailableEndDateTimeUtc.Value;
        if (endUtc <= utcNow)
            return null;

        int? stock = product.ManageInventoryMethod == ManageInventoryMethod.ManageStock
            ? Math.Max(0, await _productService.GetTotalStockQuantityAsync(product))
            : null;

        var state = utcNow < startUtc ? FlashDealState.Upcoming
            : stock == 0 ? FlashDealState.SoldOut
            : FlashDealState.Live;

        var deal = new FlashDeal
        {
            Product = product,
            Discount = discount,
            StartUtc = startUtc,
            EndUtc = endUtc,
            State = state,
            StockQuantity = stock,
            FlashPrice = Math.Max(0, product.Price - _discountService.GetDiscountAmount(discount, product.Price))
        };

        var customer = await _workContext.GetCurrentCustomerAsync();
        if (!await _customerService.IsRegisteredAsync(customer))
            deal.Eligibility = FlashDealEligibility.SignInRequired;
        else if (state == FlashDealState.Upcoming)
            deal.Eligibility = FlashDealEligibility.Eligible;
        else
        {
            var validation = await _discountService.ValidateDiscountAsync(discount, customer, []);
            if (validation.IsValid)
                deal.Eligibility = FlashDealEligibility.Eligible;
            else
            {
                var used = await _discountService.GetAllDiscountUsageHistoryAsync(discountId: discount.Id,
                    customerId: customer.Id, includeCancelledOrders: false, pageSize: 1);
                deal.Eligibility = used.TotalCount > 0 ? FlashDealEligibility.AlreadyClaimed : FlashDealEligibility.NotEligible;
            }
        }

        return deal;
    }
}

/// <summary>
/// Where a flash deal is in its life
/// </summary>
public enum FlashDealState
{
    Upcoming,
    Live,
    SoldOut
}

/// <summary>
/// Whether the current customer can get the flash price
/// </summary>
public enum FlashDealEligibility
{
    Eligible,
    SignInRequired,
    AlreadyClaimed,
    NotEligible
}

/// <summary>
/// A product's flash deal as seen by the current customer
/// </summary>
public record FlashDeal
{
    public Product Product { get; init; }
    public Discount Discount { get; init; }
    public DateTime StartUtc { get; init; }
    public DateTime EndUtc { get; init; }
    public FlashDealState State { get; init; }

    /// <summary>
    /// Units left; null when the product doesn't track stock
    /// </summary>
    public int? StockQuantity { get; init; }

    /// <summary>
    /// Price after the deal discount, in the primary store currency, before tax
    /// </summary>
    public decimal FlashPrice { get; init; }

    public FlashDealEligibility Eligibility { get; set; }

    /// <summary>
    /// Whole seconds until the deal starts (upcoming) or ends (live / sold out)
    /// </summary>
    public int SecondsRemaining =>
        (int)Math.Max(0, Math.Ceiling(((State == FlashDealState.Upcoming ? StartUtc : EndUtc) - DateTime.UtcNow).TotalSeconds));
}
