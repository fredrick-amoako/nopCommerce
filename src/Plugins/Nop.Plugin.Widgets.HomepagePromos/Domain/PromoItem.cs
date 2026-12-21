using Nop.Core;

namespace Nop.Plugin.Widgets.HomepagePromos.Domain;

/// <summary>
/// Represents a card inside a promo section (hero card, mosaic tile, banner)
/// </summary>
public class PromoItem : BaseEntity
{
    /// <summary>
    /// Gets or sets the parent section identifier
    /// </summary>
    public int SectionId { get; set; }

    /// <summary>
    /// Gets or sets the small line above the title
    /// </summary>
    public string Eyebrow { get; set; }

    /// <summary>
    /// Gets or sets the headline
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// Gets or sets the supporting text
    /// </summary>
    public string Text { get; set; }

    /// <summary>
    /// Gets or sets the button text
    /// </summary>
    public string CtaText { get; set; }

    /// <summary>
    /// Gets or sets the link; when empty the card links to <see cref="CategoryId"/>
    /// </summary>
    public string Url { get; set; }

    /// <summary>
    /// Gets or sets the linked category; its picture is used when no picture is uploaded
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// Gets or sets the uploaded picture identifier
    /// </summary>
    public int PictureId { get; set; }

    /// <summary>
    /// Gets or sets the picture shown on phones instead of <see cref="PictureId"/> (main banners only)
    /// </summary>
    public int MobilePictureId { get; set; }

    /// <summary>
    /// Gets or sets the colour theme
    /// </summary>
    public string Theme { get; set; }

    /// <summary>
    /// Gets or sets the small text above the badge value (e.g. "Save up to")
    /// </summary>
    public string BadgePrefix { get; set; }

    /// <summary>
    /// Gets or sets the large badge value (e.g. "30")
    /// </summary>
    public string BadgeValue { get; set; }

    /// <summary>
    /// Gets or sets the small text after the badge value (e.g. "%")
    /// </summary>
    public string BadgeSuffix { get; set; }

    /// <summary>
    /// Gets or sets the corner label (e.g. "Sponsored")
    /// </summary>
    public string Label { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a mosaic tile spans two columns and two rows
    /// </summary>
    public bool IsLarge { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the picture covers the whole card behind the text
    /// (hero cards and mosaic tiles) instead of sitting in a framed box
    /// </summary>
    public bool PictureFillsCard { get; set; }

    /// <summary>
    /// Gets or sets the display order
    /// </summary>
    public int DisplayOrder { get; set; }
}
