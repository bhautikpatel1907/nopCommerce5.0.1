using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Nop.Plugin.Misc.PerformanceTrends.Services;

/// <summary>
/// Periodically persists performance measurements and removes expired aggregates
/// </summary>
public class PerformanceMetricsPersistenceService : BackgroundService
{
    #region Fields

    protected readonly IServiceScopeFactory _serviceScopeFactory;
    protected readonly ILogger<PerformanceMetricsPersistenceService> _logger;

    #endregion

    #region Ctor

    public PerformanceMetricsPersistenceService(IServiceScopeFactory serviceScopeFactory,
        ILogger<PerformanceMetricsPersistenceService> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Saves measurements in batches so each request does not create a database write
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nextCleanupUtc = DateTime.MinValue;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                var performanceTrendsService = scope.ServiceProvider.GetRequiredService<IPerformanceTrendsService>();

                await performanceTrendsService.FlushPendingObservationsAsync();

                if (DateTime.UtcNow < nextCleanupUtc)
                    continue;

                await performanceTrendsService.DeleteExpiredBucketsAsync(TimeSpan.FromDays(PerformanceTrendsDefaults.RetentionDays));
                nextCleanupUtc = DateTime.UtcNow.AddHours(1);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                // A temporary storage failure must not stop measurement for the rest of the application lifetime.
                _logger.LogError(exception, "Unable to persist performance trend measurements.");
            }
        }
    }

    #endregion
}
