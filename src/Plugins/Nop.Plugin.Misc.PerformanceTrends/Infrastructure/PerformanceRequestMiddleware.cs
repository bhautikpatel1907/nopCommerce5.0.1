using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nop.Plugin.Misc.PerformanceTrends.Services;

namespace Nop.Plugin.Misc.PerformanceTrends.Infrastructure;

/// <summary>
/// Captures completed admin and storefront HTTP request timings
/// </summary>
public class PerformanceRequestMiddleware
{
    #region Fields

    private readonly RequestDelegate _next;

    #endregion

    #region Ctor

    public PerformanceRequestMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    #endregion

    #region Methods

    public async Task InvokeAsync(HttpContext context, PerformanceMetricsBuffer metricsBuffer)
    {
        if (IsExcludedRequest(context.Request.Path))
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var failed = false;

        try
        {
            await _next(context);
        }
        catch
        {
            failed = true;
            throw;
        }
        finally
        {
            stopwatch.Stop();
            var area = context.Request.Path.StartsWithSegments("/Admin", StringComparison.OrdinalIgnoreCase)
                ? "Admin"
                : "Storefront";

            metricsBuffer.RecordRequest(area, GetRouteKey(context), stopwatch.ElapsedMilliseconds,
                failed ? StatusCodes.Status500InternalServerError : context.Response.StatusCode);
        }
    }

    private static bool IsExcludedRequest(PathString path)
    {
        return path.StartsWithSegments("/Admin/PerformanceTrends/Live", StringComparison.OrdinalIgnoreCase) ||
               path.StartsWithSegments("/Plugins/PerformanceTrends", StringComparison.OrdinalIgnoreCase) ||
               path.StartsWithSegments("/lib", StringComparison.OrdinalIgnoreCase) ||
               path.StartsWithSegments("/images", StringComparison.OrdinalIgnoreCase) ||
               path.StartsWithSegments("/css", StringComparison.OrdinalIgnoreCase) ||
               path.StartsWithSegments("/js", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetRouteKey(HttpContext context)
    {
        var routeEndpoint = context.GetEndpoint() as RouteEndpoint;
        var routePattern = routeEndpoint?.RoutePattern.RawText;
        var method = context.Request.Method.ToUpperInvariant();

        if (!string.IsNullOrWhiteSpace(routePattern))
            return $"{method} {routePattern}";

        // Route templates avoid creating separate metric rows for every product ID or query string.
        var controller = context.Request.RouteValues["controller"]?.ToString() ?? "Unknown";
        var action = context.Request.RouteValues["action"]?.ToString() ?? "Unknown";
        return $"{method} {controller}/{action}";
    }

    #endregion
}
