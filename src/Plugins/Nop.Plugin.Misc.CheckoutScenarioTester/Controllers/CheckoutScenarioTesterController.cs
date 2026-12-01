using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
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
    protected readonly CurrencySettings _currencySettings;
    protected readonly ICountryService _countryService;
    protected readonly ICurrencyService _currencyService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IProductService _productService;
    protected readonly IShippingMethodsService _shippingMethodsService;
    protected readonly IShippingPluginManager _shippingPluginManager;
    protected readonly IShippingService _shippingService;
    protected readonly IStateProvinceService _stateProvinceService;
    protected readonly IStoreContext _storeContext;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public CheckoutScenarioTesterController(CurrencySettings currencySettings,
        IAclService aclService,
        ICountryService countryService,
        ICurrencyService currencyService,
        ILocalizationService localizationService,
        IProductService productService,
        IShippingMethodsService shippingMethodsService,
        IShippingPluginManager shippingPluginManager,
        IShippingService shippingService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        IWorkContext workContext)
    {
        _currencySettings = currencySettings;
        _aclService = aclService;
        _countryService = countryService;
        _currencyService = currencyService;
        _localizationService = localizationService;
        _productService = productService;
        _shippingMethodsService = shippingMethodsService;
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

        //restore the selected product and destination when the form is redisplayed
        if (model.ProductId > 0)
        {
            var store = await _storeContext.GetCurrentStoreAsync();
            var customer = await _workContext.GetCurrentCustomerAsync();
            var product = await _productService.GetProductByIdAsync(model.ProductId);
            if (await CanUseProductAsync(product, customer, store.Id))
                model.ProductDisplayName = FormatProductName(product);
        }

        if (model.CountryId > 0)
        {
            foreach (var state in await _stateProvinceService.GetStateProvincesByCountryIdAsync(model.CountryId))
                model.States.Add(new SelectListItem(state.Name, state.Id.ToString()));
        }

        model.States.Insert(0, new SelectListItem(await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.StateProvinceId.Select"), string.Empty));

        //show all configured methods so an expectation can fail for a restricted destination
        model.ShippingMethods.Add(new SelectListItem(
            await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod.Select"), string.Empty));
        foreach (var method in await _shippingMethodsService.GetAllShippingMethodsAsync())
        {
            var name = await _localizationService.GetLocalizedAsync(method, x => x.Name);
            model.ShippingMethods.Add(new SelectListItem(name, method.Id.ToString()));
        }

        //the provider returns a raw quote in the primary store currency
        var currency = await _currencyService.GetCurrencyByIdAsync(_currencySettings.PrimaryStoreCurrencyId);
        model.CurrencyCode = currency?.CurrencyCode;

        return View("~/Plugins/Misc.CheckoutScenarioTester/Views/Configure.cshtml", model);
    }

    /// <summary>
    /// Checks whether a product is eligible for a shipping scenario in the current store
    /// </summary>
    protected virtual async Task<bool> CanUseProductAsync(Product product, Customer customer, int storeId)
    {
        if (product is null || product.Deleted || !product.Published || !product.IsShipEnabled ||
            product.ProductType != ProductType.SimpleProduct || product.IsRental || product.CustomerEntersPrice)
            return false;

        var vendor = await _workContext.GetCurrentVendorAsync();

        return (vendor is null || product.VendorId == vendor.Id) &&
            await _aclService.AuthorizeAsync(product, customer) &&
            await _storeMappingService.AuthorizeAsync(product, storeId);
    }

    /// <summary>
    /// Formats a product name for the selector, including the SKU when available
    /// </summary>
    protected virtual string FormatProductName(Product product)
    {
        return string.IsNullOrWhiteSpace(product.Sku) ? product.Name : $"{product.Name} ({product.Sku})";
    }

    #endregion

    #region Methods

    [HttpGet]
    [CheckPermission(StandardPermission.Configuration.MANAGE_SHIPPING_SETTINGS)]
    public virtual async Task<IActionResult> SearchProducts(string term)
    {
        term = term?.Trim();
        if (string.IsNullOrEmpty(term) || term.Length is < 3 or > 100)
            return Json(Array.Empty<object>());

        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();
        var vendor = await _workContext.GetCurrentVendorAsync();

        //use the bounded catalog search used by the admin autocomplete
        var products = await _productService.SearchProductsAsync(pageSize: 30,
            storeId: store.Id,
            vendorId: vendor?.Id ?? 0,
            productType: ProductType.SimpleProduct,
            keywords: term,
            searchManufacturerPartNumber: false,
            searchSku: true);

        var result = new List<object>();
        foreach (var product in products)
        {
            if (!await CanUseProductAsync(product, customer, store.Id))
                continue;

            result.Add(new { label = FormatProductName(product), productid = product.Id });
            if (result.Count == 15)
                break;
        }

        return Json(result);
    }

    [HttpGet]
    [CheckPermission(StandardPermission.Configuration.MANAGE_SHIPPING_SETTINGS)]
    public virtual async Task<IActionResult> GetStatesByCountryId(int countryId)
    {
        var country = await _countryService.GetCountryByIdAsync(countryId);
        if (country is null || !country.Published || !country.AllowsShipping)
            return Json(Array.Empty<object>());

        var states = await _stateProvinceService.GetStateProvincesByCountryIdAsync(countryId);
        return Json(states.Select(state => new { id = state.Id, name = state.Name }).ToList());
    }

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
        if ((model.MinimumRate.HasValue || model.MaximumRate.HasValue) && !model.ExpectedShippingMethodId.HasValue)
            ModelState.AddModelError(nameof(model.ExpectedShippingMethodId), await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod.RequiredForRateBounds"));

        if (model.MinimumRate > model.MaximumRate)
            ModelState.AddModelError(nameof(model.MaximumRate), await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.MaximumRate.BelowMinimum"));

        if (!ModelState.IsValid)
            return await RenderAsync(model);

        //use the selected storefront and the current customer's pricing context
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();
        var product = await _productService.GetProductByIdAsync(model.ProductId);
        if (!await CanUseProductAsync(product, customer, store.Id))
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

        string expectedMethod = null;
        if (model.ExpectedShippingMethodId is int shippingMethodId)
        {
            var method = await _shippingMethodsService.GetShippingMethodByIdAsync(shippingMethodId);
            if (method == null)
            {
                ModelState.AddModelError(nameof(model.ExpectedShippingMethodId),
                    await _localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod.Invalid"));
                return await RenderAsync(model);
            }

            //the Manual provider returns the localized method name on its quote
            expectedMethod = await _localizationService.GetLocalizedAsync(method, x => x.Name);
        }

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
