using System.Text.Json;
using Nop.Data;
using Nop.Plugin.Misc.PerformanceTrends.Domain;

namespace Nop.Plugin.Misc.PerformanceTrends.Services;

/// <summary>
/// Provides historical performance data operations
/// </summary>
public class PerformanceTrendsService : IPerformanceTrendsService
{
    #region Fields

    private const int LegacyHistogramLength = 13;
    private static readonly long[] HistogramUpperBounds = [1, 5, 10, 25, 50, 100, 250, 500, 1000, 2500, 5000, 10000, 15000, 30000, 60000, 120000];

    protected readonly IRepository<PerformanceMetricBucket> _metricBucketRepository;
    protected readonly PerformanceMetricsBuffer _metricsBuffer;

    #endregion

    #region Ctor

    public PerformanceTrendsService(IRepository<PerformanceMetricBucket> metricBucketRepository,
        PerformanceMetricsBuffer metricsBuffer)
    {
        _metricBucketRepository = metricBucketRepository;
        _metricsBuffer = metricsBuffer;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Persists aggregated observations waiting in the in-memory buffer
    /// </summary>
    public async Task FlushPendingObservationsAsync()
    {
        var observations = _metricsBuffer.DrainPendingObservations();
        if (observations.Count == 0)
            return;

        var buckets = new List<PerformanceMetricBucket>();
        foreach (var group in observations.GroupBy(observation => new { observation.Category, observation.Key }))
        {
            var durations = group.Select(observation => Math.Max(0, observation.ElapsedMilliseconds)).ToArray();
            var histogram = new int[HistogramUpperBounds.Length + 1];
            foreach (var duration in durations)
                histogram[GetHistogramIndex(duration)]++;

            // A short aggregate row avoids writing one database record for every request.
            buckets.Add(new PerformanceMetricBucket
            {
                ObservedOnUtc = group.Max(observation => observation.OccurredOnUtc),
                CategoryId = (int)group.Key.Category,
                Name = group.Key.Key.Length <= 400 ? group.Key.Key : group.Key.Key[..400],
                ExecutionCount = durations.Length,
                ErrorCount = group.Count(observation => observation.Failed),
                TotalDurationMilliseconds = durations.Sum(),
                MaximumDurationMilliseconds = durations.Max(),
                DurationHistogram = JsonSerializer.Serialize(histogram)
            });
        }

        try
        {
            // Bulk insertion keeps the flush transactional and avoids partial batches.
            await _metricBucketRepository.InsertAsync(buckets);
        }
        catch
        {
            _metricsBuffer.RequeueObservations(observations);
            throw;
        }
    }

    /// <summary>
    /// Gets historical and not-yet-flushed measurements for the requested time window
    /// </summary>
    public async Task<PerformanceSnapshot> GetSnapshotAsync(TimeSpan period)
    {
        var cutoffUtc = DateTime.UtcNow.Subtract(period);
        var buckets = await _metricBucketRepository.GetAllAsync(query => query.Where(bucket => bucket.ObservedOnUtc >= cutoffUtc));
        var aggregates = new Dictionary<(PerformanceMetricCategory Category, string Name), MetricAggregate>();

        foreach (var bucket in buckets)
        {
            var key = ((PerformanceMetricCategory)bucket.CategoryId, bucket.Name);
            if (!aggregates.TryGetValue(key, out var aggregate))
                aggregates[key] = aggregate = new MetricAggregate();

            aggregate.Add(bucket);
        }

        // Include the last interval immediately, without waiting for its scheduled database flush.
        foreach (var observation in _metricsBuffer.GetPendingObservations().Where(observation => observation.OccurredOnUtc >= cutoffUtc))
        {
            var key = (observation.Category, observation.Key);
            if (!aggregates.TryGetValue(key, out var aggregate))
                aggregates[key] = aggregate = new MetricAggregate();

            aggregate.Add(observation);
        }

        return new PerformanceSnapshot
        {
            GeneratedOnUtc = DateTime.UtcNow,
            Window = period,
            Metrics = aggregates.Select(pair => pair.Value.ToSummary(pair.Key.Category, pair.Key.Name))
                .OrderByDescending(metric => metric.P95Milliseconds)
                .ToList()
        };
    }

    /// <summary>
    /// Removes performance data outside the configured retention period
    /// </summary>
    public async Task DeleteExpiredBucketsAsync(TimeSpan retentionPeriod)
    {
        var cutoffUtc = DateTime.UtcNow.Subtract(retentionPeriod);
        var expiredBuckets = await _metricBucketRepository.GetAllAsync(query => query.Where(bucket => bucket.ObservedOnUtc < cutoffUtc));
        if (expiredBuckets.Count > 0)
            await _metricBucketRepository.DeleteAsync(expiredBuckets);
    }

    private static int GetHistogramIndex(long duration)
    {
        for (var index = 0; index < HistogramUpperBounds.Length; index++)
        {
            if (duration <= HistogramUpperBounds[index])
                return index;
        }

        return HistogramUpperBounds.Length;
    }

    private static double GetPercentile(IReadOnlyList<int> histogram, int count, double percentile, long maximumDurationMilliseconds)
    {
        if (count <= 0)
            return 0;

        var target = (int)Math.Ceiling(count * percentile);
        var seen = 0;
        for (var index = 0; index < histogram.Count; index++)
        {
            seen += histogram[index];
            if (seen >= target)
                // Use the interval ceiling instead of a fixed overflow value so large measurements remain distinguishable.
                return index < HistogramUpperBounds.Length ? HistogramUpperBounds[index] : maximumDurationMilliseconds;
        }

        return 0;
    }

    #endregion

    #region Nested class

    private class MetricAggregate
    {
        private readonly int[] _histogram = new int[HistogramUpperBounds.Length + 1];

        public int Count { get; private set; }
        public int ErrorCount { get; private set; }
        public long TotalDurationMilliseconds { get; private set; }
        public long MaximumDurationMilliseconds { get; private set; }
        public DateTime LastObservedOnUtc { get; private set; }

        public void Add(PerformanceMetricBucket bucket)
        {
            Count += bucket.ExecutionCount;
            ErrorCount += bucket.ErrorCount;
            TotalDurationMilliseconds += bucket.TotalDurationMilliseconds;
            MaximumDurationMilliseconds = Math.Max(MaximumDurationMilliseconds, bucket.MaximumDurationMilliseconds);
            LastObservedOnUtc = LastObservedOnUtc > bucket.ObservedOnUtc ? LastObservedOnUtc : bucket.ObservedOnUtc;

            var histogram = JsonSerializer.Deserialize<int[]>(bucket.DurationHistogram) ?? [];

            // Earlier versions stored every duration above 10 seconds in one overflow bucket.
            // Preserve it as the new overflow bucket instead of presenting the old fixed 15-second estimate.
            if (histogram.Length == LegacyHistogramLength)
            {
                for (var index = 0; index < histogram.Length - 1; index++)
                    _histogram[index] += histogram[index];

                _histogram[^1] += histogram[^1];
                return;
            }

            for (var index = 0; index < Math.Min(histogram.Length, _histogram.Length); index++)
                _histogram[index] += histogram[index];
        }

        public void Add(PerformanceObservation observation)
        {
            Count++;
            if (observation.Failed)
                ErrorCount++;

            TotalDurationMilliseconds += observation.ElapsedMilliseconds;
            MaximumDurationMilliseconds = Math.Max(MaximumDurationMilliseconds, observation.ElapsedMilliseconds);
            LastObservedOnUtc = LastObservedOnUtc > observation.OccurredOnUtc ? LastObservedOnUtc : observation.OccurredOnUtc;
            _histogram[GetHistogramIndex(observation.ElapsedMilliseconds)]++;
        }

        public PerformanceMetricSummary ToSummary(PerformanceMetricCategory category, string name)
        {
            return new PerformanceMetricSummary
            {
                Category = category,
                Name = name,
                Count = Count,
                ErrorCount = ErrorCount,
                AverageMilliseconds = Count == 0 ? 0 : (double)TotalDurationMilliseconds / Count,
                MedianMilliseconds = GetPercentile(_histogram, Count, 0.50, MaximumDurationMilliseconds),
                P95Milliseconds = GetPercentile(_histogram, Count, 0.95, MaximumDurationMilliseconds),
                MaximumMilliseconds = MaximumDurationMilliseconds,
                LastObservedOnUtc = LastObservedOnUtc
            };
        }
    }

    #endregion
}
