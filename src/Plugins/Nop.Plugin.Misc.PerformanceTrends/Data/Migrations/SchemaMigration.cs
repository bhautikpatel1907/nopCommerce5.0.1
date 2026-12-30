using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Migrations;
using Nop.Plugin.Misc.PerformanceTrends.Domain;

namespace Nop.Plugin.Misc.PerformanceTrends.Data.Migrations;

[NopMigration("2026-12-30 00:00:00", "Misc.PerformanceTrends base schema", MigrationProcessType.Installation)]
public class SchemaMigration : Migration
{
    /// <summary>
    /// Creates the performance metric history table
    /// </summary>
    public override void Up()
    {
        this.CreateTableIfNotExists<PerformanceMetricBucket>();
    }

    /// <summary>
    /// Removes the performance metric history table
    /// </summary>
    public override void Down()
    {
        this.DeleteTableIfExists<PerformanceMetricBucket>();
    }
}
