using Nop.Core.Domain.ScheduleTasks;
using Nop.Plugin.Misc.PerformanceTrends.Services;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Misc.PerformanceTrends.Services;

/// <summary>
/// Measures scheduled task executions while delegating execution to nopCommerce's runner
/// </summary>
public class PerformanceScheduleTaskRunner : IScheduleTaskRunner
{
    #region Fields

    protected readonly PerformanceMetricsBuffer _metricsBuffer;
    protected readonly ScheduleTaskRunner _scheduleTaskRunner;

    #endregion

    #region Ctor

    public PerformanceScheduleTaskRunner(PerformanceMetricsBuffer metricsBuffer,
        ScheduleTaskRunner scheduleTaskRunner)
    {
        _metricsBuffer = metricsBuffer;
        _scheduleTaskRunner = scheduleTaskRunner;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Measures a scheduled task and preserves the original runner's execution behavior
    /// </summary>
    public async Task ExecuteAsync(ScheduleTask scheduleTask,
        bool forceRun = false,
        bool throwException = false,
        bool ensureRunOncePerPeriod = true)
    {
        if (scheduleTask is null)
        {
            await _scheduleTaskRunner.ExecuteAsync(scheduleTask, forceRun, throwException, ensureRunOncePerPeriod);
            return;
        }

        var previousStartUtc = scheduleTask.LastStartUtc;
        var previousSuccessUtc = scheduleTask.LastSuccessUtc;
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            await _scheduleTaskRunner.ExecuteAsync(scheduleTask, forceRun, throwException, ensureRunOncePerPeriod);
        }
        finally
        {
            stopwatch.Stop();

            // The core runner updates LastStartUtc only when it actually starts the task.
            if (scheduleTask.LastStartUtc.HasValue && scheduleTask.LastStartUtc != previousStartUtc)
            {
                var failed = scheduleTask.LastSuccessUtc == previousSuccessUtc;
                _metricsBuffer.RecordScheduledTask(scheduleTask.Name, scheduleTask.LastStartUtc.Value,
                    stopwatch.ElapsedMilliseconds, failed);
            }
        }
    }

    #endregion
}
