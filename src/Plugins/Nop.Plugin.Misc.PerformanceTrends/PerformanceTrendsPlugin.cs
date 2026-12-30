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
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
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

        await base.InstallAsync();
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
