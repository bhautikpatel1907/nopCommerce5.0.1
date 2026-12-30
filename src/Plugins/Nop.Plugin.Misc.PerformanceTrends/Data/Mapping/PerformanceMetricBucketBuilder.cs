using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using Nop.Plugin.Misc.PerformanceTrends.Domain;

namespace Nop.Plugin.Misc.PerformanceTrends.Data.Mapping;

/// <summary>
/// Represents a performance metric bucket entity builder
/// </summary>
public class PerformanceMetricBucketBuilder : NopEntityBuilder<PerformanceMetricBucket>
{
    /// <summary>
    /// Applies entity configuration
    /// </summary>
    /// <param name="table">Create table expression builder</param>
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(PerformanceMetricBucket.ObservedOnUtc)).AsDateTime2().NotNullable()
            .WithColumn(nameof(PerformanceMetricBucket.CategoryId)).AsInt32().NotNullable()
            .WithColumn(nameof(PerformanceMetricBucket.Name)).AsString(400).NotNullable()
            .WithColumn(nameof(PerformanceMetricBucket.ExecutionCount)).AsInt32().NotNullable()
            .WithColumn(nameof(PerformanceMetricBucket.ErrorCount)).AsInt32().NotNullable()
            .WithColumn(nameof(PerformanceMetricBucket.TotalDurationMilliseconds)).AsInt64().NotNullable()
            .WithColumn(nameof(PerformanceMetricBucket.MaximumDurationMilliseconds)).AsInt64().NotNullable()
            .WithColumn(nameof(PerformanceMetricBucket.DurationHistogram)).AsString(200).NotNullable();
    }
}
