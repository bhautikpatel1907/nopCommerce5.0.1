using Nop.Services.Common;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Plugins;

namespace Nop.Plugin.Misc.CheckoutScenarioTester;

/// <summary>
/// Represents the checkout scenario tester plugin
/// </summary>
public class CheckoutScenarioTesterPlugin : BasePlugin, IMiscPlugin
{
    #region Fields

    protected readonly ILocalizationService _localizationService;
    protected readonly IWebHelper _webHelper;

    #endregion

    #region Ctor

    public CheckoutScenarioTesterPlugin(ILocalizationService localizationService,
        IWebHelper webHelper)
    {
        _localizationService = localizationService;
        _webHelper = webHelper;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Registers the plugin's default locale resources
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task InstallLocaleResourcesAsync()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Misc.CheckoutScenarioTester.Fields.Quantity"] = "Quantity",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.Quantity.Hint"] = "Enter the number of units in the test cart.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.CountryId"] = "Country",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.CountryId.Hint"] = "Select the country for the test shipping address.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.PostalCode"] = "Postal code",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.PostalCode.Hint"] = "Enter the postal code for the test shipping address.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod"] = "Expected shipping method (optional)",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.MinimumRate"] = "Minimum expected rate (optional)",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.MinimumRate.Hint"] = "Enter the lowest acceptable quote for the expected method.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.MaximumRate"] = "Maximum expected rate (optional)",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.MaximumRate.Hint"] = "Enter the highest acceptable quote for the expected method.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.ProductId.Unavailable"] = "Select a published, shippable simple product available to this store and account.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.Quantity.Range"] = "Enter a quantity between 1 and 10,000.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.CountryId.Select"] = "Select a country",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.CountryId.Required"] = "Select a shipping country.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.CountryId.Unavailable"] = "Select a country that permits shipping.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.StateProvinceId.CountryMismatch"] = "Select a state or province in the shipping country.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.PostalCode.Required"] = "Enter a postal code.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.PostalCode.MaxLength"] = "Enter no more than 30 characters for the postal code.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod.RequiredForRateBounds"] = "Enter the shipping method to check against the rate bounds.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.MinimumRate.Range"] = "Enter a minimum rate between 0 and 1,000,000.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.MaximumRate.Range"] = "Enter a maximum rate between 0 and 1,000,000.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.MaximumRate.BelowMinimum"] = "The maximum rate must be at least the minimum rate.",
            ["Plugins.Misc.CheckoutScenarioTester.Configuration.Title"] = "Checkout Scenario Tester",
            ["Plugins.Misc.CheckoutScenarioTester.Configuration.Store"] = "Store:",
            ["Plugins.Misc.CheckoutScenarioTester.Configuration.Instructions"] = "Runs the Manual shipping provider with one cart line and your admin account's pricing context. Rates are provider quotes in the store's primary currency before checkout adjustments. No order or cart is saved.",
            ["Plugins.Misc.CheckoutScenarioTester.Configuration.Buttons.Run"] = "Run scenario",
            ["Plugins.Misc.CheckoutScenarioTester.Configuration.Errors.ProviderUnavailable"] = "The Manual (Fixed or By Weight and By Total) shipping provider is unavailable for this store and account.",
            ["Plugins.Misc.CheckoutScenarioTester.Results.Title"] = "Shipping quotes",
            ["Plugins.Misc.CheckoutScenarioTester.Results.ExpectationPassed"] = "Expectation passed.",
            ["Plugins.Misc.CheckoutScenarioTester.Results.ExpectationFailed"] = "Expectation failed.",
            ["Plugins.Misc.CheckoutScenarioTester.Results.NoShippingOptions"] = "The provider returned no shipping options.",
            ["Plugins.Misc.CheckoutScenarioTester.Results.Columns.ShippingMethod"] = "Shipping method",
            ["Plugins.Misc.CheckoutScenarioTester.Results.Columns.Rate"] = "Rate",
        });

        await InstallSelectionResourcesAsync();
        await InstallShippingMethodResourcesAsync();
    }

    /// <summary>
    /// Registers the locale resources used by the product and state selectors
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task InstallSelectionResourcesAsync()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Misc.CheckoutScenarioTester.Fields.ProductId"] = "Product",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.ProductId.Hint"] = "Type at least three characters of a product name or SKU, then select one product.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.ProductId.Required"] = "Select a product from the search results.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.ProductId.Search"] = "Search by product name or SKU",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.StateProvinceId"] = "State / province (optional)",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.StateProvinceId.Hint"] = "Select a state or province for the selected country, if applicable.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.StateProvinceId.Select"] = "Select a state / province",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.StateProvinceId.Invalid"] = "Select a valid state or province.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.StateProvinceId.LoadError"] = "States could not be loaded. Reselect the country to try again.",
        });
    }

    /// <summary>
    /// Registers the locale resources used by the shipping method selector
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task InstallShippingMethodResourcesAsync()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod.Hint"] = "Select the shipping method you expect the provider to return.",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod.Select"] = "Select a shipping method",
            ["Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod.Invalid"] = "Select an existing shipping method.",
        });
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets a configuration page URL
    /// </summary>
    public override string GetConfigurationPageUrl()
    {
        return $"{_webHelper.GetStoreLocation()}Admin/CheckoutScenarioTester/Configure";
    }

    /// <summary>
    /// Installs the plugin
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task InstallAsync()
    {
        await InstallLocaleResourcesAsync();
        await base.InstallAsync();
    }

    /// <summary>
    /// Updates the plugin and adds locale resources to existing installations
    /// </summary>
    /// <param name="currentVersion">Installed plugin version</param>
    /// <param name="targetVersion">New plugin version</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        if (currentVersion == "1.00")
            await InstallLocaleResourcesAsync();
        else if (currentVersion == "1.01")
        {
            await InstallSelectionResourcesAsync();
            await InstallShippingMethodResourcesAsync();
        }
        else if (currentVersion == "1.02")
            await InstallShippingMethodResourcesAsync();

        await base.UpdateAsync(currentVersion, targetVersion);
    }

    /// <summary>
    /// Uninstalls the plugin and removes its locale resources
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task UninstallAsync()
    {
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Misc.CheckoutScenarioTester");
        await base.UninstallAsync();
    }

    #endregion
}
