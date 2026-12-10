using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Misc.PriceListImportPreview.Services.Events;

/// <summary>
/// Adds the price list import preview to the catalog menu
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
        var plugin = await _pluginManager.LoadPluginBySystemNameAsync("Misc.PriceListImportPreview");
        if (plugin is null)
            return;

        var catalogMenu = eventMessage.RootMenuItem.GetItemBySystemName("Catalog");
        if (catalogMenu is null || catalogMenu.ContainsSystemName("Misc.PriceListImportPreview"))
            return;

        catalogMenu.ChildNodes.Add(new AdminMenuItem
        {
            SystemName = "Misc.PriceListImportPreview",
            Title = await _localizationService.GetResourceAsync("Plugins.Misc.PriceListImportPreview.Configuration.Title"),
            IconClass = "far fa-dot-circle",
            Url = _adminMenu.GetMenuItemUrl("PriceListImportPreview", "Configure"),
            PermissionNames = [StandardPermission.Catalog.PRICE_LISTS_IMPORT_EXPORT]
        });
    }

    #endregion
}
