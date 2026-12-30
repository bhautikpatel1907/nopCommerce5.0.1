using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Web.Infrastructure;
using Nop.Plugin.Misc.PerformanceTrends.Controllers;

namespace Nop.Plugin.Misc.PerformanceTrends.Infrastructure;

/// <summary>
/// Represents plugin route provider
/// </summary>
public class RouteProvider : BaseRouteProvider, IRouteProvider
{
    /// <summary>
    /// Registers plugin routes
    /// </summary>
    /// <param name="endpointRouteBuilder">Route builder</param>
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(name: "Plugin.Misc.PerformanceTrends.Configure",
            pattern: "Admin/PerformanceTrends/Configure",
            defaults: new { controller = "PerformanceTrends", action = "Configure", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute(name: "Plugin.Misc.PerformanceTrends.Live",
            pattern: "Admin/PerformanceTrends/Live",
            defaults: new { controller = "PerformanceTrends", action = "Live", area = AreaNames.ADMIN });
    }

    /// <summary>
    /// Gets a priority of route provider
    /// </summary>
    public int Priority => 0;
}
