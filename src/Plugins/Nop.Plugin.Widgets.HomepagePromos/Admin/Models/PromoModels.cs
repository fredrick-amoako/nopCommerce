using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Plugin.Widgets.HomepagePromos.Domain;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Widgets.HomepagePromos.Admin.Models;

/// <summary>
/// Represents the plugin configuration model
/// </summary>
public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Configuration.HideDefaultSlider")]
    public bool HideDefaultSlider { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Configuration.ShowDealsFirst")]
    public bool ShowDealsFirst { get; set; }
}

/// <summary>
/// Represents the promo list page: publish status, sections grid and publish history
/// </summary>
public record PromoSectionSearchModel : BaseSearchModel
{
    public bool HasPublication { get; set; }
    public int LiveVersion { get; set; }
    public DateTime? LivePublishedOn { get; set; }
    public string LivePublishedBy { get; set; }
    public bool HasUnpublishedChanges { get; set; }
    public bool CanManage { get; set; }
    public bool CanPublish { get; set; }
    public string PreviewUrl { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether any draft section exists (no sections shows the "add samples" offer)
    /// </summary>
    public bool HasSections { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Publish.Note")]
    public string PublishNote { get; set; }

    public PromoPublicationSearchModel PublicationSearchModel { get; set; } = new();
}

public record PromoSectionListModel : BasePagedListModel<PromoSectionModel>;

/// <summary>
/// Represents a promo section
/// </summary>
public record PromoSectionModel : BaseNopEntityModel, IStoreMappingSupportedModel
{
    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.Name")]
    public string Name { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.SectionType")]
    public int SectionTypeId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.SectionType")]
    public string SectionTypeName { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.Title")]
    public string Title { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.Subtitle")]
    public string Subtitle { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.ViewAllUrl")]
    public string ViewAllUrl { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.CategoryId")]
    public int CategoryId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.MaxProducts")]
    public int MaxProducts { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.WidgetZone")]
    public string WidgetZone { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.WidgetZone")]
    public string WidgetZoneName { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.DisplayOrder")]
    public int DisplayOrder { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.Published")]
    public bool Published { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.StartDate")]
    [UIHint("DateTimeNullable")]
    public DateTime? StartDateUtc { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.EndDate")]
    [UIHint("DateTimeNullable")]
    public DateTime? EndDateUtc { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.Schedule")]
    public string Schedule { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.ItemCount")]
    public int ItemCount { get; set; }

    public bool UsesItems { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Section.Fields.LimitedToStores")]
    public IList<int> SelectedStoreIds { get; set; } = new List<int>();

    public IList<SelectListItem> AvailableStores { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableSectionTypes { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableWidgetZones { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableCategories { get; set; } = new List<SelectListItem>();

    public PromoItemSearchModel PromoItemSearchModel { get; set; } = new();

    /// <summary>
    /// Gets a value indicating whether a section type holds cards rather than products
    /// </summary>
    public static bool TypeUsesItems(PromoSectionType type) =>
        type is PromoSectionType.MainBanner or PromoSectionType.HeroCarousel or PromoSectionType.EventBanner
            or PromoSectionType.PromoMosaic or PromoSectionType.AdBanner;
}

public record PromoItemSearchModel : BaseSearchModel
{
    public int SectionId { get; set; }
}

public record PromoItemListModel : BasePagedListModel<PromoItemModel>;

/// <summary>
/// Represents a card in a section
/// </summary>
public record PromoItemModel : BaseNopEntityModel
{
    public int SectionId { get; set; }

    public PromoSectionType SectionType { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.Eyebrow")]
    public string Eyebrow { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.Title")]
    public string Title { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.Text")]
    public string Text { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.CtaText")]
    public string CtaText { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.Url")]
    public string Url { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.CategoryId")]
    public int CategoryId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.PictureId")]
    [UIHint("Picture")]
    public int PictureId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.MobilePictureId")]
    [UIHint("Picture")]
    public int MobilePictureId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.PictureId")]
    public string PictureThumbnailUrl { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.Link")]
    public string LinkSummary { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.Theme")]
    public string Theme { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.BadgePrefix")]
    public string BadgePrefix { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.BadgeValue")]
    public string BadgeValue { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.BadgeSuffix")]
    public string BadgeSuffix { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.Label")]
    public string Label { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.IsLarge")]
    public bool IsLarge { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.PictureFillsCard")]
    public bool PictureFillsCard { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.HomepagePromos.Item.Fields.DisplayOrder")]
    public int DisplayOrder { get; set; }

    public IList<SelectListItem> AvailableCategories { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableThemes { get; set; } = new List<SelectListItem>();
}

public record PromoPublicationSearchModel : BaseSearchModel;

public record PromoPublicationListModel : BasePagedListModel<PromoPublicationModel>;

/// <summary>
/// Represents a published version
/// </summary>
public record PromoPublicationModel : BaseNopEntityModel
{
    public int Version { get; set; }
    public DateTime PublishedOn { get; set; }
    public string PublishedBy { get; set; }
    public string Note { get; set; }
    public int SectionCount { get; set; }
    public bool IsLive { get; set; }
}
