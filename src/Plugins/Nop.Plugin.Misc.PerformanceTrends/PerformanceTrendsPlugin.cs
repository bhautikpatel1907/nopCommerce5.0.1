using Nop.Services.Common;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Plugins;

namespace Nop.Plugin.Misc.PerformanceTrends;

/// <summary>
/// Represents the performance trends plugin
/// </summary>
public class PerformanceTrendsPlugin : BasePlugin, IMiscPlugin
{
    #region Fields

    protected readonly ILocalizationService _localizationService;
    protected readonly IWebHelper _webHelper;

    #endregion

    #region Ctor

    public PerformanceTrendsPlugin(ILocalizationService localizationService,
        IWebHelper webHelper)
    {
        _localizationService = localizationService;
        _webHelper = webHelper;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets the configuration page URL
    /// </summary>
    public override string GetConfigurationPageUrl()
    {
        return $"{_webHelper.GetStoreLocation()}Admin/PerformanceTrends/Configure";
    }

    /// <summary>
    /// Installs the plugin and adds its default locale resources
    /// </summary>
    public override async Task InstallAsync()
    {
        await UpdateLocaleResourcesAsync();

        await base.InstallAsync();
    }

    /// <summary>
    /// Applies plugin updates and refreshes locale resources for existing installations
    /// </summary>
    /// <param name="currentVersion">Currently installed plugin version</param>
    /// <param name="targetVersion">Plugin version being installed</param>
    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        // Keep resource changes available to merchants who already installed an earlier plugin version.
        await UpdateLocaleResourcesAsync();

        await base.UpdateAsync(currentVersion, targetVersion);
    }

    /// <summary>
    /// Adds or updates the plugin's default locale resources
    /// </summary>
    private Task UpdateLocaleResourcesAsync()
    {
        return _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Title"] = "Performance trends",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Description"] = "Review storefront and admin request and MVC action timings alongside scheduled-task performance.",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Window"] = "Time window",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Window.Hint"] = "Choose the time window used to summarize recent measurements.",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Fields.WindowHours"] = "Time window",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Fields.WindowHours.Hint"] = "Choose the time window used to summarize recent measurements.",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Window.1Hour"] = "Last hour",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Window.24Hours"] = "Last 24 hours",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.LiveStatus.Connected"] = "Live updates connected",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.LiveStatus.Disconnected"] = "Live updates disconnected",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.State.Normal"] = "NORMAL",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.State.Elevated"] = "ELEVATED",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.State.Critical"] = "CRITICAL",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.State.Waiting"] = "WAITING FOR DATA",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.State.Hint"] = "Health state uses the slowest request or MVC action 95th percentile in the selected time window: elevated at 1,000 ms, critical at 3,000 ms, or critical when a server error is recorded.",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Monitor.Eyebrow"] = "Live system telemetry",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Metric.Operations"] = "Measurement samples",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Metric.Errors"] = "Recorded error events",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Metric.SlowestP95"] = "Slowest request/action P95",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Chart.Title"] = "Slowest route and action latency",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Chart.Description"] = "P95 latency for the five slowest request routes or MVC actions. Samples refresh every 15 seconds and summarize the selected time window.",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Chart.NoData"] = "Waiting for request and action measurements",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Chart.Normal"] = "Normal: under 1,000 ms",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Chart.Elevated"] = "Elevated: 1,000–2,999 ms",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Chart.Critical"] = "Critical: 3,000 ms or more",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Chart.Start"] = "15 minutes ago",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Chart.End"] = "Now",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Methods.ShowAll"] = "Show all activity",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Methods.ShowSlow"] = "Show critical and slow only",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Methods.Title"] = "Activity details",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Methods.Hint"] = "The list starts with routes, actions, and tasks at or above 1,000 ms P95 or with recorded errors. Show all activity to inspect the complete list.",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Methods.Showing"] = "Showing",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Methods.Of"] = "of",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Methods.Activities"] = "activities",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Methods.NoSlow"] = "No critical or slow activity in this time window.",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Empty"] = "No performance measurements have been collected for this time window yet.",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.CorrelationNote"] = "Scheduled-task activity and request slowdowns are shown together for investigation. Overlap does not by itself prove cause.",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.Category"] = "Activity type",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.Category.Storefront"] = "Storefront request",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.Category.Admin"] = "Admin request",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.Category.ScheduledTask"] = "Scheduled task",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.Name"] = "Route, action, or task",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.Count"] = "Executions",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.Errors"] = "Errors",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.Average"] = "Average (ms)",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.Median"] = "Median (ms)",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.P95"] = "95th percentile (ms)",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.Maximum"] = "Maximum (ms)",
            [$"{PerformanceTrendsDefaults.ResourcePrefix}.Results.LastObserved"] = "Last observed (UTC)"
        });
    }

    /// <summary>
    /// Uninstalls the plugin and removes its locale resources
    /// </summary>
    public override async Task UninstallAsync()
    {
        await _localizationService.DeleteLocaleResourcesAsync(PerformanceTrendsDefaults.ResourcePrefix);
        await base.UninstallAsync();
    }

    #endregion
}
