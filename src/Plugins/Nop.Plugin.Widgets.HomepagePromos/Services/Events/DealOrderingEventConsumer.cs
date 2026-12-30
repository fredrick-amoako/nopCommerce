using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Discounts;
using Nop.Core.Events;
using Nop.Services.Events;
using Nop.Services.Logging;

namespace Nop.Plugin.Widgets.HomepagePromos.Services.Events;

/// <summary>
/// Puts deals first again whenever something that decides what's a deal, or where it shows, changes:
/// a product (its price, old price or "show on home page"), a product's categories, or a discount
/// </summary>
public class DealOrderingEventConsumer :
    IConsumer<EntityInsertedEvent<Product>>,
    IConsumer<EntityUpdatedEvent<Product>>,
    IConsumer<EntityInsertedEvent<ProductCategory>>,
    IConsumer<EntityInsertedEvent<Discount>>,
    IConsumer<EntityUpdatedEvent<Discount>>,
    IConsumer<EntityDeletedEvent<Discount>>,
    IConsumer<EntityInsertedEvent<DiscountProductMapping>>,
    IConsumer<EntityDeletedEvent<DiscountProductMapping>>,
    IConsumer<EntityInsertedEvent<DiscountCategoryMapping>>,
    IConsumer<EntityDeletedEvent<DiscountCategoryMapping>>
{
    private readonly DealOrderingService _dealOrderingService;
    private readonly ILogger _logger;

    public DealOrderingEventConsumer(DealOrderingService dealOrderingService, ILogger logger)
    {
        _dealOrderingService = dealOrderingService;
        _logger = logger;
    }

    private async Task ReorderAsync()
    {
        try
        {
            await _dealOrderingService.ReorderAsync();
        }
        catch (Exception ex)
        {
            //never stop staff saving a product or discount because the reorder failed
            await _logger.ErrorAsync("Homepage promotions: couldn't put deals first", ex);
        }
    }

    public Task HandleEventAsync(EntityInsertedEvent<Product> eventMessage) => ReorderAsync();
    public Task HandleEventAsync(EntityUpdatedEvent<Product> eventMessage) => ReorderAsync();
    public Task HandleEventAsync(EntityInsertedEvent<ProductCategory> eventMessage) => ReorderAsync();
    public Task HandleEventAsync(EntityInsertedEvent<Discount> eventMessage) => ReorderAsync();
    public Task HandleEventAsync(EntityUpdatedEvent<Discount> eventMessage) => ReorderAsync();
    public Task HandleEventAsync(EntityDeletedEvent<Discount> eventMessage) => ReorderAsync();
    public Task HandleEventAsync(EntityInsertedEvent<DiscountProductMapping> eventMessage) => ReorderAsync();
    public Task HandleEventAsync(EntityDeletedEvent<DiscountProductMapping> eventMessage) => ReorderAsync();
    public Task HandleEventAsync(EntityInsertedEvent<DiscountCategoryMapping> eventMessage) => ReorderAsync();
    public Task HandleEventAsync(EntityDeletedEvent<DiscountCategoryMapping> eventMessage) => ReorderAsync();
}
