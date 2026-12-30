using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;

namespace Nop.Plugin.Misc.PerformanceTrends.Infrastructure;

/// <summary>
/// Adds request measurement before nopCommerce executes matched endpoints
/// </summary>
public class PerformanceMiddlewareStartup : INopStartup
{
    /// <summary>
    /// No additional services are required at this stage
    /// </summary>
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <summary>
    /// Adds middleware after routing and authorization but before endpoint execution
    /// </summary>
    public void Configure(IApplicationBuilder application)
    {
        application.UseMiddleware<PerformanceRequestMiddleware>();
    }

    /// <summary>
    /// Gets order of this startup configuration implementation
    /// </summary>
    public int Order => 800;
}
