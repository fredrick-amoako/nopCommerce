namespace Nop.Plugin.Widgets.HomepagePromos.Domain;

/// <summary>
/// Represents the kind of block a promo section renders
/// </summary>
public enum PromoSectionType
{
    /// <summary>
    /// Full-width banner made of uploaded images; several banners rotate as slides
    /// </summary>
    MainBanner = 5,

    /// <summary>
    /// Large promo cards in a horizontal carousel
    /// </summary>
    HeroCarousel = 10,

    /// <summary>
    /// Wide sale banner; the first card is the main message, the second the "coming next" teaser
    /// </summary>
    EventBanner = 20,

    /// <summary>
    /// Product shelf filled with products that have an old (crossed-out) price
    /// </summary>
    DealShelf = 30,

    /// <summary>
    /// Product shelf filled with products from one category
    /// </summary>
    CategoryShelf = 40,

    /// <summary>
    /// Grid of promo tiles; tiles marked large span two columns and two rows
    /// </summary>
    PromoMosaic = 50,

    /// <summary>
    /// Full-width banner, typically a sponsored placement
    /// </summary>
    AdBanner = 60,

    /// <summary>
    /// Scrolling row of the latest approved 4 and 5 star product reviews
    /// </summary>
    CustomerReviews = 70,

    /// <summary>
    /// Time-limited deals from one category, each with a countdown, its stock left and a sold-out state
    /// </summary>
    FlashSale = 80
}
