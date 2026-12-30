using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Nop.Plugin.Misc.PerformanceTrends.Services;

namespace Nop.Plugin.Misc.PerformanceTrends.Infrastructure;

/// <summary>
/// Captures the execution time of MVC controller actions
/// </summary>
public class PerformanceActionFilter : IAsyncActionFilter
{
    #region Fields

    protected readonly PerformanceMetricsBuffer _metricsBuffer;

    #endregion

    #region Ctor

    public PerformanceActionFilter(PerformanceMetricsBuffer metricsBuffer)
    {
        _metricsBuffer = metricsBuffer;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Measures an MVC action while preserving the normal action result and exception flow
    /// </summary>
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.HttpContext.Request.Path.StartsWithSegments("/Admin/PerformanceTrends/Live", StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var routeValues = context.ActionDescriptor.RouteValues;
        var controller = routeValues.TryGetValue("controller", out var controllerName) ? controllerName : null;
        var action = routeValues.TryGetValue("action", out var actionName) ? actionName : null;
        var isAdmin = context.HttpContext.Request.Path.StartsWithSegments("/Admin", StringComparison.OrdinalIgnoreCase);
        var statusCode = context.HttpContext.Response.StatusCode;

        try
        {
            var executedContext = await next();
            if (executedContext.Exception is not null && !executedContext.ExceptionHandled)
                statusCode = StatusCodes.Status500InternalServerError;
        }
        catch
        {
            statusCode = StatusCodes.Status500InternalServerError;
            throw;
        }
        finally
        {
            stopwatch.Stop();

            // Action-level rows complement full request timings and help narrow down slow MVC endpoints.
            _metricsBuffer.RecordRequest(isAdmin ? "Admin" : "Storefront",
                $"Action: {controller ?? "Unknown"}.{action ?? "Unknown"}", stopwatch.ElapsedMilliseconds, statusCode);
        }
    }

    #endregion
}
