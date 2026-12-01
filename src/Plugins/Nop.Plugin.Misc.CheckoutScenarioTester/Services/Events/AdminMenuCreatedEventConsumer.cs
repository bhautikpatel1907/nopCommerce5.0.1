using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Misc.CheckoutScenarioTester.Services.Events;

/// <summary>
/// Adds the checkout scenario tester to the shipping menu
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
    /// Handles the admin menu created event
    /// </summary>
    /// <param name="eventMessage">Event message</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task HandleEventAsync(AdminMenuCreatedEvent eventMessage)
    {
        //the event can run before plugin installation is complete
        var plugin = await _pluginManager.LoadPluginBySystemNameAsync(CheckoutScenarioTesterDefaults.SystemName);
        if (plugin is null)
            return;

        var shippingMenu = eventMessage.RootMenuItem.GetItemBySystemName("Shipping");
        if (shippingMenu is null || shippingMenu.ContainsSystemName(CheckoutScenarioTesterDefaults.SystemName))
            return;

        shippingMenu.ChildNodes.Add(new AdminMenuItem
        {
            SystemName = CheckoutScenarioTesterDefaults.SystemName,
            Title = await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Configuration.Title"),
            IconClass = "far fa-dot-circle",
            Url = _adminMenu.GetMenuItemUrl("CheckoutScenarioTester", "Configure"),
            PermissionNames = [StandardPermission.Configuration.MANAGE_SHIPPING_SETTINGS]
        });
    }

    #endregion
}
