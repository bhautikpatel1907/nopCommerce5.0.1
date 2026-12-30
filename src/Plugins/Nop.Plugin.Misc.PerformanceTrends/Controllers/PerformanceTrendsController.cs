using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Misc.PerformanceTrends.Models;
using Nop.Plugin.Misc.PerformanceTrends.Services;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.PerformanceTrends.Controllers;

/// <summary>
/// Represents the performance trends admin controller
/// </summary>
[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class PerformanceTrendsController : BasePluginController
{
    #region Fields

    protected readonly IPerformanceTrendsService _performanceTrendsService;

    #endregion

    #region Ctor

    public PerformanceTrendsController(IPerformanceTrendsService performanceTrendsService)
    {
        _performanceTrendsService = performanceTrendsService;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Displays the performance trends dashboard
    /// </summary>
    [CheckPermission(StandardPermission.Configuration.MANAGE_SETTINGS)]
    public async Task<IActionResult> Configure(int windowHours = 24)
    {
        windowHours = windowHours == 1 ? 1 : 24;

        var model = new PerformanceTrendsModel
        {
            Snapshot = await _performanceTrendsService.GetSnapshotAsync(TimeSpan.FromHours(windowHours)),
            WindowHours = windowHours
        };

        return View("~/Plugins/Misc.PerformanceTrends/Views/Configure.cshtml", model);
    }

    /// <summary>
    /// Streams current performance snapshots to the authorized admin dashboard
    /// </summary>
    [HttpGet]
    [CheckPermission(StandardPermission.Configuration.MANAGE_SETTINGS)]
    public async Task Live(int windowHours = 24)
    {
        windowHours = windowHours == 1 ? 1 : 24;
        Response.ContentType = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers.Append("X-Accel-Buffering", "no");

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        while (!HttpContext.RequestAborted.IsCancellationRequested)
        {
            var snapshot = await _performanceTrendsService.GetSnapshotAsync(TimeSpan.FromHours(windowHours));
            var json = JsonSerializer.Serialize(snapshot, jsonOptions);
            await Response.WriteAsync($"data: {json}\n\n", HttpContext.RequestAborted);
            await Response.Body.FlushAsync(HttpContext.RequestAborted);

            await Task.Delay(TimeSpan.FromSeconds(15), HttpContext.RequestAborted);
        }
    }

    #endregion
}
