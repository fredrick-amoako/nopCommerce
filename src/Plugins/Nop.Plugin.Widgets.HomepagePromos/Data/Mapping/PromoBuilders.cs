using System.Data;
using FluentMigrator.Builders.Create.Table;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;
using Nop.Plugin.Widgets.HomepagePromos.Domain;

namespace Nop.Plugin.Widgets.HomepagePromos.Data.Mapping;

/// <summary>
/// Represents the promo section entity builder
/// </summary>
public class PromoSectionBuilder : NopEntityBuilder<PromoSection>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(PromoSection.Name)).AsString(200).NotNullable()
            .WithColumn(nameof(PromoSection.Title)).AsString(400).Nullable()
            .WithColumn(nameof(PromoSection.Subtitle)).AsString(400).Nullable()
            .WithColumn(nameof(PromoSection.ViewAllUrl)).AsString(1000).Nullable()
            .WithColumn(nameof(PromoSection.WidgetZone)).AsString(100).NotNullable();
    }
}

/// <summary>
/// Represents the promo item entity builder
/// </summary>
public class PromoItemBuilder : NopEntityBuilder<PromoItem>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(PromoItem.SectionId)).AsInt32().ForeignKey<PromoSection>(onDelete: Rule.Cascade)
            .WithColumn(nameof(PromoItem.Eyebrow)).AsString(200).Nullable()
            .WithColumn(nameof(PromoItem.Title)).AsString(400).Nullable()
            .WithColumn(nameof(PromoItem.Text)).AsString(1000).Nullable()
            .WithColumn(nameof(PromoItem.CtaText)).AsString(100).Nullable()
            .WithColumn(nameof(PromoItem.Url)).AsString(1000).Nullable()
            .WithColumn(nameof(PromoItem.Theme)).AsString(20).Nullable()
            .WithColumn(nameof(PromoItem.BadgePrefix)).AsString(50).Nullable()
            .WithColumn(nameof(PromoItem.BadgeValue)).AsString(20).Nullable()
            .WithColumn(nameof(PromoItem.BadgeSuffix)).AsString(20).Nullable()
            .WithColumn(nameof(PromoItem.Label)).AsString(50).Nullable();
    }
}

/// <summary>
/// Represents the promo publication entity builder
/// </summary>
public class PromoPublicationBuilder : NopEntityBuilder<PromoPublication>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(PromoPublication.LayoutJson)).AsString(int.MaxValue).NotNullable()
            .WithColumn(nameof(PromoPublication.Note)).AsString(400).Nullable();
    }
}
