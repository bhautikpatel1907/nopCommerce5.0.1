using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Misc.CheckoutScenarioTester.Models;

/// <summary>
/// Represents the configuration and results for a shipping scenario
/// </summary>
public record ScenarioModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Misc.CheckoutScenarioTester.Fields.ProductId")]
    public int ProductId { get; set; }

    [NopResourceDisplayName("Plugins.Misc.CheckoutScenarioTester.Fields.Quantity")]
    public int Quantity { get; set; } = 1;

    [NopResourceDisplayName("Plugins.Misc.CheckoutScenarioTester.Fields.CountryId")]
    public int CountryId { get; set; }

    [NopResourceDisplayName("Plugins.Misc.CheckoutScenarioTester.Fields.StateProvinceId")]
    public int? StateProvinceId { get; set; }

    [NopResourceDisplayName("Plugins.Misc.CheckoutScenarioTester.Fields.PostalCode")]
    public string PostalCode { get; set; }

    [NopResourceDisplayName("Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod")]
    public int? ExpectedShippingMethodId { get; set; }

    [NopResourceDisplayName("Plugins.Misc.CheckoutScenarioTester.Fields.MinimumRate")]
    public decimal? MinimumRate { get; set; }

    [NopResourceDisplayName("Plugins.Misc.CheckoutScenarioTester.Fields.MaximumRate")]
    public decimal? MaximumRate { get; set; }

    [BindNever]
    public IList<SelectListItem> Countries { get; set; } = new List<SelectListItem>();

    [BindNever]
    public IList<SelectListItem> States { get; set; } = new List<SelectListItem>();

    [BindNever]
    public string ProductDisplayName { get; set; }

    [BindNever]
    public IList<SelectListItem> ShippingMethods { get; set; } = new List<SelectListItem>();

    [BindNever]
    public string CurrencyCode { get; set; }

    [BindNever]
    public string StoreName { get; set; }

    [BindNever]
    public ScenarioResult Result { get; set; }
}
