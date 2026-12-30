using System.Collections.Concurrent;

namespace Nop.Plugin.Misc.PerformanceTrends.Services;

/// <summary>
/// Stores a bounded rolling set of performance observations for the live dashboard
/// </summary>
public class PerformanceMetricsBuffer
{
    #region Fields

    private const int MaximumPendingObservationCount = 20000;

    private readonly ConcurrentQueue<PerformanceObservation> _pendingObservations = new();
    private int _observationCount;

    #endregion

    #region Methods

    /// <summary>
    /// Records a completed storefront or admin request
    /// </summary>
    public void RecordRequest(string area, string route, long elapsedMilliseconds, int statusCode)
    {
        var category = string.Equals(area, "Admin", StringComparison.OrdinalIgnoreCase)
            ? PerformanceMetricCategory.Admin
            : PerformanceMetricCategory.Storefront;

        AddObservation(new PerformanceObservation(DateTime.UtcNow, category, route,
            elapsedMilliseconds, statusCode >= 500));
    }

    /// <summary>
    /// Records a completed scheduled task
    /// </summary>
    public void RecordScheduledTask(string taskName, DateTime startedOnUtc, long elapsedMilliseconds, bool failed)
    {
        AddObservation(new PerformanceObservation(startedOnUtc, PerformanceMetricCategory.ScheduledTask,
            taskName, elapsedMilliseconds, failed));
    }

    /// <summary>
    /// Drains observations for periodic database aggregation
    /// </summary>
    public IList<PerformanceObservation> DrainPendingObservations()
    {
        var observations = new List<PerformanceObservation>();
        while (_pendingObservations.TryDequeue(out var observation))
        {
            Interlocked.Decrement(ref _observationCount);
            observations.Add(observation);
        }

        return observations;
    }

    /// <summary>
    /// Returns a failed persistence batch to the bounded in-memory queue
    /// </summary>
    public void RequeueObservations(IEnumerable<PerformanceObservation> observations)
    {
        foreach (var observation in observations)
            AddObservation(observation);
    }

    /// <summary>
    /// Gets a snapshot of observations waiting for the next database flush
    /// </summary>
    public IList<PerformanceObservation> GetPendingObservations()
    {
        return _pendingObservations.ToArray();
    }

    private void AddObservation(PerformanceObservation observation)
    {
        _pendingObservations.Enqueue(observation);
        Interlocked.Increment(ref _observationCount);

        while (Volatile.Read(ref _observationCount) > MaximumPendingObservationCount)
        {
            if (!_pendingObservations.TryDequeue(out _))
                continue;

            Interlocked.Decrement(ref _observationCount);
        }
    }

    #endregion
}

/// <summary>
/// Represents the kind of operation measured
/// </summary>
public enum PerformanceMetricCategory
{
    Storefront = 1,
    Admin = 2,
    ScheduledTask = 3
}

/// <summary>
/// Represents a completed operation observation
/// </summary>
public record PerformanceObservation(DateTime OccurredOnUtc,
    PerformanceMetricCategory Category,
    string Key,
    long ElapsedMilliseconds,
    bool Failed);

/// <summary>
/// Represents summarized performance data for one route or task
/// </summary>
public class PerformanceMetricSummary
{
    public PerformanceMetricCategory Category { get; init; }
    public string Name { get; init; }
    public int Count { get; init; }
    public int ErrorCount { get; init; }
    public double AverageMilliseconds { get; init; }
    public double MedianMilliseconds { get; init; }
    public double P95Milliseconds { get; init; }
    public long MaximumMilliseconds { get; init; }
    public DateTime LastObservedOnUtc { get; init; }
}

/// <summary>
/// Represents a performance dashboard snapshot
/// </summary>
public class PerformanceSnapshot
{
    public DateTime GeneratedOnUtc { get; init; }
    public TimeSpan Window { get; init; }
    public IList<PerformanceMetricSummary> Metrics { get; init; } = [];
}
