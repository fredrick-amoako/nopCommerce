using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Migrations;
using Nop.Plugin.Widgets.HomepagePromos.Domain;

namespace Nop.Plugin.Widgets.HomepagePromos.Data.Migrations;

[NopMigration("2026-11-29 00:00:00", "Widgets.HomepagePromos schema", MigrationProcessType.Installation)]
public class SchemaMigration : Migration
{
    /// <summary>
    /// Collect the UP migration expressions
    /// </summary>
    public override void Up()
    {
        this.CreateTableIfNotExists<PromoSection>();
        this.CreateTableIfNotExists<PromoItem>();
        this.CreateTableIfNotExists<PromoPublication>();
    }

    /// <summary>
    /// Collects the DOWN migration expressions
    /// </summary>
    public override void Down()
    {
        this.DeleteTableIfExists<PromoItem>();
        this.DeleteTableIfExists<PromoSection>();
        this.DeleteTableIfExists<PromoPublication>();
    }
}
