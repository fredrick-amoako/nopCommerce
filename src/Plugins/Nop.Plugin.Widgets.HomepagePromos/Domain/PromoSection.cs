using Nop.Core;
using Nop.Core.Domain.Stores;

namespace Nop.Plugin.Widgets.HomepagePromos.Domain;

/// <summary>
/// Represents a draft home page promo section. Customers never see these rows directly;
/// they see the latest <see cref="PromoPublication"/> snapshot.
/// </summary>
public class PromoSection : BaseEntity, IStoreMappingSupported
{
    /// <summary>
    /// Gets or sets the admin-only name
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the section type identifier
    /// </summary>
    public int SectionTypeId { get; set; }

    /// <summary>
    /// Gets or sets the heading shown above shelves and mosaics
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// Gets or sets the line shown under the heading
    /// </summary>
    public string Subtitle { get; set; }

    /// <summary>
    /// Gets or sets the "View all" link of a shelf
    /// </summary>
    public string ViewAllUrl { get; set; }

    /// <summary>
    /// Gets or sets the category a category shelf lists
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of products in a shelf
    /// </summary>
    public int MaxProducts { get; set; }

    /// <summary>
    /// Gets or sets the home page widget zone the section renders in
    /// </summary>
    public string WidgetZone { get; set; }

    /// <summary>
    /// Gets or sets the display order within the widget zone
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the section is switched on
    /// </summary>
    public bool Published { get; set; }

    /// <summary>
    /// Gets or sets the date and time the section starts showing
    /// </summary>
    public DateTime? StartDateUtc { get; set; }

    /// <summary>
    /// Gets or sets the date and time the section stops showing
    /// </summary>
    public DateTime? EndDateUtc { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the section is limited to certain stores
    /// </summary>
    public bool LimitedToStores { get; set; }

    /// <summary>
    /// Gets or sets when the section was last changed
    /// </summary>
    public DateTime UpdatedOnUtc { get; set; }

    /// <summary>
    /// Gets or sets the section type
    /// </summary>
    public PromoSectionType SectionType
    {
        get => (PromoSectionType)SectionTypeId;
        set => SectionTypeId = (int)value;
    }
}
