using Nop.Core.Configuration;

namespace Nop.Plugin.Widgets.HomepagePromos;

/// <summary>
/// Represents plugin settings
/// </summary>
public class HomepagePromosSettings : ISettings
{
    /// <summary>
    /// Gets or sets a value indicating whether to hide the stock image slider while a hero carousel is shown
    /// </summary>
    public bool HideDefaultSlider { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to put deals (old price or active discount) first on the home page and in categories
    /// </summary>
    public bool ShowDealsFirst { get; set; }
}
