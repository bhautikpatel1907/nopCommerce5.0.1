using Nop.Core;

namespace Nop.Plugin.Misc.PerformanceTrends.Domain;

/// <summary>
/// Represents a short interval of aggregated request or scheduled-task measurements
/// </summary>
public class PerformanceMetricBucket : BaseEntity
{
    public DateTime ObservedOnUtc { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; }
    public int ExecutionCount { get; set; }
    public int ErrorCount { get; set; }
    public long TotalDurationMilliseconds { get; set; }
    public long MaximumDurationMilliseconds { get; set; }
    public string DurationHistogram { get; set; }
}
