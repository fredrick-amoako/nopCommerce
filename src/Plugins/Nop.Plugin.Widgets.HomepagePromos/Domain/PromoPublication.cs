using Nop.Core;

namespace Nop.Plugin.Widgets.HomepagePromos.Domain;

/// <summary>
/// Represents a published version of the promo layout. The storefront renders the newest one.
/// </summary>
public class PromoPublication : BaseEntity
{
    /// <summary>
    /// Gets or sets the version number, starting at 1
    /// </summary>
    public int Version { get; set; }

    /// <summary>
    /// Gets or sets the serialized <see cref="Services.PromoLayout"/>
    /// </summary>
    public string LayoutJson { get; set; }

    /// <summary>
    /// Gets or sets an optional note describing the change
    /// </summary>
    public string Note { get; set; }

    /// <summary>
    /// Gets or sets the customer who published
    /// </summary>
    public int PublishedByCustomerId { get; set; }

    /// <summary>
    /// Gets or sets when it was published
    /// </summary>
    public DateTime PublishedOnUtc { get; set; }
}
