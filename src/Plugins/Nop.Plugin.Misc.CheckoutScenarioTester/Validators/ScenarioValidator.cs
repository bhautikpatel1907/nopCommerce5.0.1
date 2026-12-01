using FluentValidation;
using Nop.Plugin.Misc.CheckoutScenarioTester.Models;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;

namespace Nop.Plugin.Misc.CheckoutScenarioTester.Validators;

/// <summary>
/// Represents a shipping scenario validator
/// </summary>
public class ScenarioValidator : BaseNopValidator<ScenarioModel>
{
    public ScenarioValidator(ILocalizationService localizationService)
    {
        RuleFor(model => model.ProductId)
            .GreaterThan(0)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.ProductId.Required"));

        RuleFor(model => model.Quantity)
            .InclusiveBetween(1, 10000)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.Quantity.Range"));

        RuleFor(model => model.CountryId)
            .GreaterThan(0)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.CountryId.Required"));

        RuleFor(model => model.StateProvinceId)
            .GreaterThan(0)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.StateProvinceId.Invalid"));

        RuleFor(model => model.PostalCode)
            .NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.PostalCode.Required"));

        RuleFor(model => model.PostalCode)
            .MaximumLength(30)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.PostalCode.MaxLength"));

        RuleFor(model => model.ExpectedMethod)
            .MaximumLength(400)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.ExpectedMethod.MaxLength"));

        RuleFor(model => model.MinimumRate)
            .Must(rate => !rate.HasValue || rate.Value is >= 0m and <= 1000000m)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.MinimumRate.Range"));

        RuleFor(model => model.MaximumRate)
            .Must(rate => !rate.HasValue || rate.Value is >= 0m and <= 1000000m)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.CheckoutScenarioTester.Fields.MaximumRate.Range"));
    }
}
