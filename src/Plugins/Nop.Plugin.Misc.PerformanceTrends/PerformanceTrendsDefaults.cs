namespace Nop.Plugin.Misc.PerformanceTrends;

/// <summary>
/// Represents defaults used by the performance trends plugin
/// </summary>
public static class PerformanceTrendsDefaults
{
    /// <summary>
    /// Gets the plugin system name
    /// </summary>
    public static string SystemName => "Misc.PerformanceTrends";

    /// <summary>
    /// Gets the plugin resource prefix
    /// </summary>
    public static string ResourcePrefix => "Plugins.Misc.PerformanceTrends";

    /// <summary>
    /// Gets the default metric retention period in days
    /// </summary>
    public static int RetentionDays => 7;
}
