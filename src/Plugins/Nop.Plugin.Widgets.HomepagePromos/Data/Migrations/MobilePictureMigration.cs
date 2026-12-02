using FluentMigrator;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Plugin.Widgets.HomepagePromos.Domain;

namespace Nop.Plugin.Widgets.HomepagePromos.Data.Migrations;

/// <summary>
/// Adds the phone picture used by main banners to stores that installed version 1.00
/// </summary>
[NopMigration("2026-12-01 00:00:00", "Widgets.HomepagePromos main banner mobile picture", MigrationProcessType.Update)]
public class MobilePictureMigration : Migration
{
    public override void Up()
    {
        var table = NameCompatibilityManager.GetTableName(typeof(PromoItem));
        if (!Schema.Table(table).Column(nameof(PromoItem.MobilePictureId)).Exists())
            Alter.Table(table).AddColumn(nameof(PromoItem.MobilePictureId)).AsInt32().NotNullable().WithDefaultValue(0);
    }

    public override void Down()
    {
        //nothing to do
    }
}
