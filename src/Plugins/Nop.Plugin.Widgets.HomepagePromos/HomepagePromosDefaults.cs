using Nop.Core.Caching;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Widgets.HomepagePromos;

/// <summary>
/// Represents plugin constants
/// </summary>
public static class HomepagePromosDefaults
{
    /// <summary>
    /// Gets the plugin system name
    /// </summary>
    public static string SystemName => "Widgets.HomepagePromos";

    /// <summary>
    /// Gets the virtual path of the plugin folder
    /// </summary>
    public static string PluginPath => "~/Plugins/Widgets.HomepagePromos";

    /// <summary>
    /// Gets the query string that shows the draft layout to admins instead of the published one
    /// </summary>
    public static string PreviewQueryParameter => "promopreview";

    /// <summary>
    /// Gets the admin menu item system name
    /// </summary>
    public static string MenuSystemName => "Homepage promotions";

    /// <summary>
    /// Gets the schedule task that puts deals first, so dated discounts move up when they start and back when they end
    /// </summary>
    public static class DealOrderingTask
    {
        public static string Name => "Put deals first (Homepage promotions)";
        public static string Type => "Nop.Plugin.Widgets.HomepagePromos.Services.DealOrderingTask";
        public static int Period => 3600;
    }

    /// <summary>
    /// Gets the home page widget zones a section can be placed in, in page order
    /// </summary>
    public static IReadOnlyList<string> WidgetZones { get; } =
    [
        PublicWidgetZones.HomepageTop,
        PublicWidgetZones.HomepageBeforeCategories,
        PublicWidgetZones.HomepageBeforeProducts,
        PublicWidgetZones.HomepageBeforeBestSellers,
        PublicWidgetZones.HomepageBottom
    ];

    /// <summary>
    /// Gets the product page zone that shows a flash deal's countdown and stock
    /// </summary>
    public static string FlashDealProductZone => PublicWidgetZones.ProductPriceBottom;

    /// <summary>
    /// Gets the product box zone that shows a flash deal badge
    /// </summary>
    public static string FlashDealProductBoxZone => PublicWidgetZones.ProductBoxAddinfoBefore;

    /// <summary>
    /// Gets the colour themes the storefront stylesheet defines. "blue", "navy" and "sky" follow the store's
    /// theme colours; "bright" is a fixed bright blue that stays the same whatever those are set to.
    /// </summary>
    public static IReadOnlyList<string> Themes { get; } = ["blue", "bright", "navy", "yellow", "sky", "mint", "blush", "light"];

    /// <summary>
    /// Gets the lowest star rating a review needs to appear in a customer reviews section
    /// </summary>
    public static int MinimumReviewRating => 4;

    /// <summary>
    /// Gets the longest side, in pixels, of a picture that covers a whole hero card or mosaic tile
    /// </summary>
    public static int FillPictureSize => 1200;

    #region Routes

    public static class Routes
    {
        public static string ConfigurationRouteName => "Plugin.Widgets.HomepagePromos.Configure";
    }

    #endregion

    #region Caching

    /// <summary>
    /// Key for the published (live) layout
    /// </summary>
    public static CacheKey LiveLayoutCacheKey => new("Nop.plugins.widgets.homepagepromos.live");

    #endregion

    #region Permissions

    public static class Permissions
    {
        public const string VIEW = "HomepagePromos.View";
        public const string MANAGE = "HomepagePromos.Manage";
        public const string PUBLISH = "HomepagePromos.Publish";
    }

    #endregion
}
