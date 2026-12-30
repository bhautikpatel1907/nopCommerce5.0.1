namespace Nop.Plugin.Misc.PerformanceTrends.Services;

/// <summary>
/// Provides historical performance data operations
/// </summary>
public interface IPerformanceTrendsService
{
    /// <summary>
    /// Persists aggregated observations waiting in the in-memory buffer
    /// </summary>
    Task FlushPendingObservationsAsync();

    /// <summary>
    /// Gets a historical performance snapshot
    /// </summary>
    Task<PerformanceSnapshot> GetSnapshotAsync(TimeSpan period);

    /// <summary>
    /// Deletes metric buckets older than the retention period
    /// </summary>
    Task DeleteExpiredBucketsAsync(TimeSpan retentionPeriod);
}
