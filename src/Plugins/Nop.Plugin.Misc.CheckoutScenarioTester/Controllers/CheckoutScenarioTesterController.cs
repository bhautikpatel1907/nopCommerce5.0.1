using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Misc.CheckoutScenarioTester.Models;
using Nop.Services.Catalog;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.CheckoutScenarioTester.Controllers;

/// <summary>
/// Represents the checkout scenario tester controller
/// </summary>
[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class CheckoutScenarioTesterController : BasePluginController
{
    #region Fields

    protected readonly IAclService _aclService;
    protected readonly ICountryService _countryService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IProductService _productService;
    protected readonly IShippingPluginManager _shippingPluginManager;
    protected readonly IShippingService _shippingService;
    protected readonly IStateProvinceService _stateProvinceService;
    protected readonly IStoreContext _storeContext;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public CheckoutScenarioTesterController(IAclService aclService,
        ICountryService countryService,
        ILocalizationService localizationService,
        IProductService productService,
        IShippingPluginManager shippingPluginManager,
        IShippingService shippingService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        IWorkContext workContext)
    {
        _aclService = aclService;
        _countryService = countryService;
        _localizationService = localizationService;
        _productService = productService;
        _shippingPluginManager = shippingPluginManager;
        _shippingService = shippingService;
        _stateProvinceService = stateProvinceService;
        _storeContext = storeContext;
        _storeMappingService = storeMappingService;
        _workContext = workContext;
    }

    #endregion

    #region Utilities

    protected virtual async Task<IActionResult> RenderAsync(ScenarioModel model)
    {
        model.StoreName = (await _storeContext.GetCurrentStoreAsync()).Name;
        model.Countries = (await _countryService.GetAllCountriesForShippingAsync())
            .Select(country => new SelectListItem(country.Name, country.Id.ToString()))
            .ToList();

        model.Countries.Insert(0, new SelectListItem(await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.CountryId.Select"), string.Empty));

        return View("~/Plugins/Misc.CheckoutScenarioTester/Views/Configure.cshtml", model);
    }

    #endregion

    #region Methods

    [HttpGet]
    [CheckPermission(StandardPermission.Configuration.MANAGE_SHIPPING_SETTINGS)]
    public async Task<IActionResult> Configure()
    {
        return await RenderAsync(new ScenarioModel());
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_SHIPPING_SETTINGS)]
    public async Task<IActionResult> Configure(ScenarioModel model)
    {
        //validate rate expectations before querying the provider
        if ((model.MinimumRate.HasValue || model.MaximumRate.HasValue) && string.IsNullOrWhiteSpace(model.ExpectedMethod))
            ModelState.AddModelError(nameof(model.ExpectedMethod), await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod.RequiredForRateBounds"));

        if (model.MinimumRate > model.MaximumRate)
            ModelState.AddModelError(nameof(model.MaximumRate), await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.MaximumRate.BelowMinimum"));

        if (!ModelState.IsValid)
            return await RenderAsync(model);

        //use the selected storefront and the current customer's pricing context
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();
        var product = await _productService.GetProductByIdAsync(model.ProductId);
        if (product is null || product.Deleted || !product.Published || !product.IsShipEnabled ||
            product.ProductType != ProductType.SimpleProduct || product.IsRental || product.CustomerEntersPrice ||
            !await _aclService.AuthorizeAsync(product, customer) || !await _storeMappingService.AuthorizeAsync(product, store.Id))
        {
            ModelState.AddModelError(nameof(model.ProductId), await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.ProductId.Unavailable"));
            return await RenderAsync(model);
        }

        var country = await _countryService.GetCountryByIdAsync(model.CountryId);
        if (country is null || !country.Published || !country.AllowsShipping)
            ModelState.AddModelError(nameof(model.CountryId), await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.CountryId.Unavailable"));

        if (model.StateProvinceId is int stateId)
        {
            var states = await _stateProvinceService.GetStateProvincesByCountryIdAsync(model.CountryId);
            if (!states.Any(state => state.Id == stateId))
                ModelState.AddModelError(nameof(model.StateProvinceId), await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.StateProvinceId.CountryMismatch"));
        }

        if (!ModelState.IsValid)
            return await RenderAsync(model);

        if (!(await _shippingPluginManager.LoadActivePluginsAsync(customer, store.Id, CheckoutScenarioTesterDefaults.ShippingProviderSystemName)).Any())
        {
            ModelState.AddModelError(string.Empty, await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Configuration.Errors.ProviderUnavailable"));
            return await RenderAsync(model);
        }

        //build an in-memory cart line for the provider without persisting a shopping cart item
        var item = new ShoppingCartItem
        {
            ShoppingCartType = ShoppingCartType.ShoppingCart,
            StoreId = store.Id,
            CustomerId = customer.Id,
            ProductId = product.Id,
            Quantity = model.Quantity
        };
        var address = new Address
        {
            CountryId = model.CountryId,
            StateProvinceId = model.StateProvinceId,
            ZipPostalCode = model.PostalCode.Trim()
        };
        //request quotes only from the supported provider
        var response = await _shippingService.GetShippingOptionsAsync([item], address, customer, CheckoutScenarioTesterDefaults.ShippingProviderSystemName, store.Id);
        var quotes = response.ShippingOptions.Select(option => new ScenarioQuote(option.Name, option.Rate)).ToArray();
        //provider errors leave the expectation unevaluated
        var expectedMethod = model.ExpectedMethod?.Trim();
        bool? expectationMet = response.Errors.Count > 0 || string.IsNullOrEmpty(expectedMethod)
            ? null
            : quotes.Any(quote => string.Equals(quote.Name, expectedMethod, StringComparison.OrdinalIgnoreCase) &&
                (!model.MinimumRate.HasValue || quote.Rate >= model.MinimumRate.Value) &&
                (!model.MaximumRate.HasValue || quote.Rate <= model.MaximumRate.Value));

        model.Result = new ScenarioResult(quotes, response.Errors.ToArray(), expectationMet);
        return await RenderAsync(model);
    }

    #endregion
}
