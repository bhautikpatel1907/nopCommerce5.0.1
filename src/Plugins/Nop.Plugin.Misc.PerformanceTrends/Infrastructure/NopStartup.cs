using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Plugin.Misc.PerformanceTrends.Services;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Misc.PerformanceTrends.Infrastructure;

/// <summary>
/// Represents object for the configuring services and middleware on application startup
/// </summary>
public class NopStartup : INopStartup
{
    /// <summary>
    /// Adds and configures plugin services
    /// </summary>
    /// <param name="services">Collection of service descriptors</param>
    /// <param name="configuration">Application configuration</param>
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<PerformanceMetricsBuffer>();
        services.AddScoped<IPerformanceTrendsService, PerformanceTrendsService>();
        services.AddScoped<PerformanceActionFilter>();
        services.Configure<MvcOptions>(options => options.Filters.AddService<PerformanceActionFilter>());
        services.AddHostedService<PerformanceMetricsPersistenceService>();

        // Register the original runner as a concrete service so the wrapper can time each execution
        // without calling the wrapped IScheduleTaskRunner registration recursively.
        services.AddTransient<ScheduleTaskRunner>();
        services.AddTransient<IScheduleTaskRunner, PerformanceScheduleTaskRunner>();
    }

    /// <summary>
    /// Adds request timing before nopCommerce endpoint execution
    /// </summary>
    /// <param name="application">Builder for configuring an application's request pipeline</param>
    public void Configure(IApplicationBuilder application)
    {
    }

    /// <summary>
    /// Gets order of this startup configuration implementation
    /// </summary>
    public int Order => 3000;
}
