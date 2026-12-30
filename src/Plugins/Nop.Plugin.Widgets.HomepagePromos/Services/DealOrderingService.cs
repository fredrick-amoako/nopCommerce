using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Discounts;
using Nop.Data;
using Nop.Services.Configuration;

namespace Nop.Plugin.Widgets.HomepagePromos.Services;

/// <summary>
/// Moves deals to the front of the home page products block and of every category's product list,
/// keeping the existing order inside the deals and inside everything else.
/// A deal is a product with a crossed-out old price above its price, or one covered right now by an active
/// product or category discount that needs no coupon.
/// </summary>
public class DealOrderingService
{
    #region Fields

    private readonly IRepository<Discount> _discountRepository;
    private readonly IRepository<DiscountCategoryMapping> _discountCategoryRepository;
    private readonly IRepository<DiscountProductMapping> _discountProductRepository;
    private readonly IRepository<Product> _productRepository;
    private readonly IRepository<ProductCategory> _productCategoryRepository;
    private readonly ISettingService _settingService;
    private readonly IStaticCacheManager _staticCacheManager;

    #endregion

    #region Ctor

    public DealOrderingService(IRepository<Discount> discountRepository,
        IRepository<DiscountCategoryMapping> discountCategoryRepository,
        IRepository<DiscountProductMapping> discountProductRepository,
        IRepository<Product> productRepository,
        IRepository<ProductCategory> productCategoryRepository,
        ISettingService settingService,
        IStaticCacheManager staticCacheManager)
    {
        _discountRepository = discountRepository;
        _discountCategoryRepository = discountCategoryRepository;
        _discountProductRepository = discountProductRepository;
        _productRepository = productRepository;
        _productCategoryRepository = productCategoryRepository;
        _settingService = settingService;
        _staticCacheManager = staticCacheManager;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Gets the identifiers of products that are deals right now
    /// </summary>
    private async Task<HashSet<int>> GetDealProductIdsAsync(IList<ProductCategory> productCategories)
    {
        var now = DateTime.UtcNow;
        var dealIds = (await _productRepository.GetAllAsync(query =>
                query.Where(p => !p.Deleted && p.OldPrice > p.Price)))
            .Select(p => p.Id)
            .ToHashSet();

        var activeDiscountIds = (await _discountRepository.GetAllAsync(query =>
                query.Where(d => d.IsActive && !d.RequiresCouponCode &&
                    (!d.StartDateUtc.HasValue || d.StartDateUtc <= now) &&
                    (!d.EndDateUtc.HasValue || d.EndDateUtc >= now))))
            .Select(d => d.Id)
            .ToHashSet();
        if (!activeDiscountIds.Any())
            return dealIds;

        var discountedProductIds = (await _discountProductRepository.GetAllAsync(query =>
                query.Where(m => activeDiscountIds.Contains(m.DiscountId))))
            .Select(m => m.EntityId);
        dealIds.UnionWith(discountedProductIds);

        var discountedCategoryIds = (await _discountCategoryRepository.GetAllAsync(query =>
                query.Where(m => activeDiscountIds.Contains(m.DiscountId))))
            .Select(m => m.EntityId)
            .ToHashSet();
        dealIds.UnionWith(productCategories.Where(pc => discountedCategoryIds.Contains(pc.CategoryId)).Select(pc => pc.ProductId));

        return dealIds;
    }

    /// <summary>
    /// Puts deals first and renumbers the display order; returns the items whose order changed
    /// </summary>
    private static List<T> Reorder<T>(IEnumerable<T> items, Func<T, int> getProductId,
        Func<T, int> getOrder, Action<T, int> setOrder, Func<T, int> getId, HashSet<int> dealIds)
    {
        var sorted = items
            .OrderBy(item => dealIds.Contains(getProductId(item)) ? 0 : 1)
            .ThenBy(getOrder)
            .ThenBy(getId)
            .ToList();

        var changed = new List<T>();
        for (var i = 0; i < sorted.Count; i++)
        {
            if (getOrder(sorted[i]) == i)
                continue;
            setOrder(sorted[i], i);
            changed.Add(sorted[i]);
        }

        return changed;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Puts deals first on the home page and in every category, if the setting is on
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task ReorderAsync()
    {
        var settings = await _settingService.LoadSettingAsync<HomepagePromosSettings>();
        if (!settings.ShowDealsFirst)
            return;

        var productCategories = await _productCategoryRepository.GetAllAsync(query => query);
        var dealIds = await GetDealProductIdsAsync(productCategories);

        var homepageProducts = await _productRepository.GetAllAsync(query =>
            query.Where(p => !p.Deleted && p.ShowOnHomepage));
        var changedProducts = Reorder(homepageProducts, p => p.Id, p => p.DisplayOrder,
            (p, order) => p.DisplayOrder = order, p => p.Id, dealIds);

        var changedMappings = productCategories
            .GroupBy(pc => pc.CategoryId)
            .SelectMany(category => Reorder(category, pc => pc.ProductId, pc => pc.DisplayOrder,
                (pc, order) => pc.DisplayOrder = order, pc => pc.Id, dealIds))
            .ToList();

        //saved without entity events, so saving a product here doesn't start another reorder
        if (changedProducts.Any())
            await _productRepository.UpdateAsync(changedProducts, publishEvent: false);
        if (changedMappings.Any())
            await _productCategoryRepository.UpdateAsync(changedMappings, publishEvent: false);

        if (changedProducts.Any())
            await _staticCacheManager.RemoveByPrefixAsync(NopEntityCacheDefaults<Product>.Prefix);
        if (changedMappings.Any())
            await _staticCacheManager.RemoveByPrefixAsync(NopEntityCacheDefaults<ProductCategory>.Prefix);
    }

    #endregion
}
