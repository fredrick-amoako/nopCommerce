using System.Text.Json;
using System.Text.Json.Serialization;
using Nop.Core.Caching;
using Nop.Core.Domain.Customers;
using Nop.Plugin.Widgets.HomepagePromos.Domain;
using Nop.Services.Stores;

namespace Nop.Plugin.Widgets.HomepagePromos.Services;

/// <summary>
/// Turns the draft sections into published versions and serves the live version to the storefront
/// </summary>
public class PromoPublishingService
{
    #region Fields

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IStaticCacheManager _staticCacheManager;
    private readonly IStoreMappingService _storeMappingService;
    private readonly PromoService _promoService;

    #endregion

    #region Ctor

    public PromoPublishingService(IStaticCacheManager staticCacheManager,
        IStoreMappingService storeMappingService,
        PromoService promoService)
    {
        _staticCacheManager = staticCacheManager;
        _storeMappingService = storeMappingService;
        _promoService = promoService;
    }

    #endregion

    #region Utilities

    private static string Serialize(PromoLayout layout) => JsonSerializer.Serialize(layout, JsonOptions);

    private static PromoLayout Deserialize(string json)
    {
        if (string.IsNullOrEmpty(json))
            return new PromoLayout();
        try
        {
            return JsonSerializer.Deserialize<PromoLayout>(json, JsonOptions) ?? new PromoLayout();
        }
        catch (JsonException)
        {
            return new PromoLayout();
        }
    }

    #endregion

    #region Methods

    /// <summary>
    /// Builds a layout from the current draft rows
    /// </summary>
    public async Task<PromoLayout> BuildDraftLayoutAsync()
    {
        var layout = new PromoLayout();

        foreach (var section in await _promoService.GetSectionsAsync())
        {
            var items = await _promoService.GetItemsBySectionIdAsync(section.Id);
            var storeIds = section.LimitedToStores
                ? (await _storeMappingService.GetStoresIdsWithAccessAsync(section)).OrderBy(id => id).ToList()
                : [];

            layout.Sections.Add(new PromoLayout.Section
            {
                Id = section.Id,
                Name = section.Name,
                SectionType = section.SectionType,
                Title = section.Title,
                Subtitle = section.Subtitle,
                ViewAllUrl = section.ViewAllUrl,
                CategoryId = section.CategoryId,
                MaxProducts = section.MaxProducts,
                WidgetZone = section.WidgetZone,
                DisplayOrder = section.DisplayOrder,
                Published = section.Published,
                StartDateUtc = section.StartDateUtc,
                EndDateUtc = section.EndDateUtc,
                StoreIds = storeIds,
                Items = items.Select(item => new PromoLayout.Item
                {
                    Eyebrow = item.Eyebrow,
                    Title = item.Title,
                    Text = item.Text,
                    CtaText = item.CtaText,
                    Url = item.Url,
                    CategoryId = item.CategoryId,
                    PictureId = item.PictureId,
                    MobilePictureId = item.MobilePictureId,
                    Theme = item.Theme,
                    BadgePrefix = item.BadgePrefix,
                    BadgeValue = item.BadgeValue,
                    BadgeSuffix = item.BadgeSuffix,
                    Label = item.Label,
                    IsLarge = item.IsLarge,
                    PictureFillsCard = item.PictureFillsCard
                }).ToList()
            });
        }

        return layout;
    }

    /// <summary>
    /// Gets the layout customers currently see (cached until the next publish)
    /// </summary>
    public async Task<PromoLayout> GetLiveLayoutAsync()
    {
        return await _staticCacheManager.GetAsync(HomepagePromosDefaults.LiveLayoutCacheKey, async () =>
            Deserialize((await _promoService.GetLatestPublicationAsync())?.LayoutJson));
    }

    /// <summary>
    /// Gets a value indicating whether the draft differs from the live version
    /// </summary>
    public async Task<bool> HasUnpublishedChangesAsync()
    {
        var latest = await _promoService.GetLatestPublicationAsync();
        var draft = await BuildDraftLayoutAsync();
        return latest == null ? draft.Sections.Count > 0 : latest.LayoutJson != Serialize(draft);
    }

    /// <summary>
    /// Publishes the current draft as a new version
    /// </summary>
    /// <param name="customer">Customer who publishes</param>
    /// <param name="note">Optional change note</param>
    public async Task<PromoPublication> PublishDraftAsync(Customer customer, string note)
    {
        return await InsertPublicationAsync(Serialize(await BuildDraftLayoutAsync()), customer, note);
    }

    /// <summary>
    /// Publishes an earlier version again as the newest version (a rollback). The draft is not changed.
    /// </summary>
    public async Task<PromoPublication> RepublishAsync(PromoPublication publication, Customer customer)
    {
        ArgumentNullException.ThrowIfNull(publication);
        return await InsertPublicationAsync(publication.LayoutJson, customer, $"Rolled back to version {publication.Version}");
    }

    /// <summary>
    /// Gets the number of sections stored in a publication
    /// </summary>
    public static int CountSections(PromoPublication publication) => Deserialize(publication?.LayoutJson).Sections.Count;

    private async Task<PromoPublication> InsertPublicationAsync(string layoutJson, Customer customer, string note)
    {
        var latest = await _promoService.GetLatestPublicationAsync();
        var publication = new PromoPublication
        {
            Version = (latest?.Version ?? 0) + 1,
            LayoutJson = layoutJson,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            PublishedByCustomerId = customer?.Id ?? 0,
            PublishedOnUtc = DateTime.UtcNow
        };

        await _promoService.InsertPublicationAsync(publication);
        await _staticCacheManager.RemoveAsync(HomepagePromosDefaults.LiveLayoutCacheKey);

        return publication;
    }

    #endregion
}
