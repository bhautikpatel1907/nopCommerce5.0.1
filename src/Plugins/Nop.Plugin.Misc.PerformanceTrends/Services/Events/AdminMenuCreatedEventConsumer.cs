using Nop.Plugin.Misc.PerformanceTrends;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Misc.PerformanceTrends.Services.Events;

/// <summary>
/// Adds the performance trends dashboard to the admin system menu
/// </summary>
public class AdminMenuCreatedEventConsumer : IConsumer<AdminMenuCreatedEvent>
{
    #region Fields

    protected readonly IAdminMenu _adminMenu;
    protected readonly ILocalizationService _localizationService;
    protected readonly IPluginManager<IPlugin> _pluginManager;

    #endregion

    #region Ctor

    public AdminMenuCreatedEventConsumer(IAdminMenu adminMenu,
        ILocalizationService localizationService,
        IPluginManager<IPlugin> pluginManager)
    {
        _adminMenu = adminMenu;
        _localizationService = localizationService;
        _pluginManager = pluginManager;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Adds the plugin menu item when the admin menu is created
    /// </summary>
    public async Task HandleEventAsync(AdminMenuCreatedEvent eventMessage)
    {
        var plugin = await _pluginManager.LoadPluginBySystemNameAsync(PerformanceTrendsDefaults.SystemName);
        if (plugin is null)
            return;

        var systemMenu = eventMessage.RootMenuItem.GetItemBySystemName("System");
        if (systemMenu is null || systemMenu.ContainsSystemName(PerformanceTrendsDefaults.SystemName))
            return;

        systemMenu.ChildNodes.Add(new AdminMenuItem
        {
            SystemName = PerformanceTrendsDefaults.SystemName,
            Title = await _localizationService.GetResourceAsync($"{PerformanceTrendsDefaults.ResourcePrefix}.Configuration.Title"),
            IconClass = "far fa-chart-bar",
            Url = _adminMenu.GetMenuItemUrl("PerformanceTrends", "Configure"),
            PermissionNames = [StandardPermission.Configuration.MANAGE_SETTINGS]
        });
    }

    #endregion
}
