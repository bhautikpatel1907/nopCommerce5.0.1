using Nop.Plugin.Misc.PerformanceTrends.Services;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Misc.PerformanceTrends.Models;

/// <summary>
/// Represents the performance trends dashboard model
/// </summary>
public class PerformanceTrendsModel
{
    public PerformanceSnapshot Snapshot { get; set; }
    [NopResourceDisplayName("Plugins.Misc.PerformanceTrends.Fields.WindowHours")]
    public int WindowHours { get; set; } = 24;
}
