using Nop.Plugin.Widgets.HomepagePromos.Domain;
using Nop.Plugin.Widgets.HomepagePromos.Services;
using Nop.Web.Framework.Models;
using Nop.Web.Models.Catalog;

namespace Nop.Plugin.Widgets.HomepagePromos.Public.Models;

/// <summary>
/// Represents the promo sections rendered in one home page widget zone
/// </summary>
public record PromoZoneModel : BaseNopModel
{
    public bool IsPreview { get; set; }
    public bool ShowPreviewRibbon { get; set; }
    public bool HideDefaultSlider { get; set; }
    public List<PromoBlockModel> Blocks { get; set; } = [];
}

/// <summary>
/// Represents one promo section ready to render
/// </summary>
public record PromoBlockModel : BaseNopModel
{
    public int Id { get; set; }
    public PromoSectionType SectionType { get; set; }
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public string ViewAllUrl { get; set; }
    public List<PromoCardModel> Cards { get; set; } = [];
    public IList<ProductOverviewModel> Products { get; set; } = [];
    public List<PromoReviewModel> Reviews { get; set; } = [];
    public List<FlashDealModel> FlashDeals { get; set; } = [];
}

/// <summary>
/// Represents a flash deal as the current customer sees it (banner card, product page or product box)
/// </summary>
public record FlashDealModel : BaseNopModel
{
    public int ProductId { get; set; }
    public string Name { get; set; }
    public string Url { get; set; }
    public string ImageUrl { get; set; }
    public string OldPrice { get; set; }
    public string FlashPrice { get; set; }
    public int PercentOff { get; set; }
    public FlashDealState State { get; set; }
    public FlashDealEligibility Eligibility { get; set; }

    /// <summary>
    /// Units left; null when stock isn't tracked
    /// </summary>
    public int? StockQuantity { get; set; }

    /// <summary>
    /// Seconds until the deal starts (upcoming) or ends (live / sold out)
    /// </summary>
    public int SecondsRemaining { get; set; }

    public string LoginUrl { get; set; }
}

/// <summary>
/// Represents one product review shown in a customer reviews section
/// </summary>
public record PromoReviewModel : BaseNopModel
{
    public int Rating { get; set; }
    public string Title { get; set; }
    public string Text { get; set; }
    public string CustomerName { get; set; }
    public string Date { get; set; }
    public string ProductName { get; set; }
    public string ProductUrl { get; set; }
}

/// <summary>
/// Represents one card with its link and picture resolved
/// </summary>
public record PromoCardModel : BaseNopModel
{
    public string Eyebrow { get; set; }
    public string Title { get; set; }
    public string Text { get; set; }
    public string CtaText { get; set; }
    public string Url { get; set; }
    public string ImageUrl { get; set; }
    public string MobileImageUrl { get; set; }
    public string ThemeClass { get; set; }
    public string BadgePrefix { get; set; }
    public string BadgeValue { get; set; }
    public string BadgeSuffix { get; set; }
    public string Label { get; set; }
    public bool IsLarge { get; set; }
    public bool PictureFillsCard { get; set; }
}
