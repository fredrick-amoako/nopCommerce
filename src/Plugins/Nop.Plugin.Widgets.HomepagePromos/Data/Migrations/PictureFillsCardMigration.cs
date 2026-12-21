using FluentMigrator;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Plugin.Widgets.HomepagePromos.Domain;

namespace Nop.Plugin.Widgets.HomepagePromos.Data.Migrations;

/// <summary>
/// Adds the "picture fills the card" option to stores that installed an earlier version
/// </summary>
[NopMigration("2026-12-20 00:00:00", "Widgets.HomepagePromos picture fills card", MigrationProcessType.Update)]
public class PictureFillsCardMigration : Migration
{
    public override void Up()
    {
        var table = NameCompatibilityManager.GetTableName(typeof(PromoItem));
        if (!Schema.Table(table).Column(nameof(PromoItem.PictureFillsCard)).Exists())
            Alter.Table(table).AddColumn(nameof(PromoItem.PictureFillsCard)).AsBoolean().NotNullable().WithDefaultValue(false);
    }

    public override void Down()
    {
        //nothing to do
    }
}
