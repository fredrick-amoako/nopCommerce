using Nop.Plugin.Widgets.HomepagePromos.Domain;

namespace Nop.Plugin.Widgets.HomepagePromos.Services;

/// <summary>
/// Represents a snapshot of every promo section and card. Publishing freezes the draft rows
/// into one of these so later edits don't reach customers until the next publish.
/// </summary>
public record PromoLayout
{
    public List<Section> Sections { get; init; } = [];

    public record Section
    {
        public int Id { get; init; }
        public string Name { get; init; }
        public PromoSectionType SectionType { get; init; }
        public string Title { get; init; }
        public string Subtitle { get; init; }
        public string ViewAllUrl { get; init; }
        public int CategoryId { get; init; }
        public int MaxProducts { get; init; }
        public string WidgetZone { get; init; }
        public int DisplayOrder { get; init; }
        public bool Published { get; init; }
        public DateTime? StartDateUtc { get; init; }
        public DateTime? EndDateUtc { get; init; }

        /// <summary>
        /// Store identifiers the section is limited to; empty means every store
        /// </summary>
        public List<int> StoreIds { get; init; } = [];

        public List<Item> Items { get; init; } = [];

        /// <summary>
        /// Gets a value indicating whether the section should show right now in the given store
        /// </summary>
        public bool IsVisible(int storeId, DateTime utcNow) =>
            Published
            && (StartDateUtc == null || StartDateUtc <= utcNow)
            && (EndDateUtc == null || EndDateUtc >= utcNow)
            && (StoreIds.Count == 0 || StoreIds.Contains(storeId));
    }

    public record Item
    {
        public string Eyebrow { get; init; }
        public string Title { get; init; }
        public string Text { get; init; }
        public string CtaText { get; init; }
        public string Url { get; init; }
        public int CategoryId { get; init; }
        public int PictureId { get; init; }
        //omitted when unset so layouts published before this field existed still compare equal to the draft
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        public int MobilePictureId { get; init; }
        public string Theme { get; init; }
        public string BadgePrefix { get; init; }
        public string BadgeValue { get; init; }
        public string BadgeSuffix { get; init; }
        public string Label { get; init; }
        public bool IsLarge { get; init; }
        //omitted when unset, like MobilePictureId, so older publications still compare equal to the draft
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        public bool PictureFillsCard { get; init; }
    }
}
