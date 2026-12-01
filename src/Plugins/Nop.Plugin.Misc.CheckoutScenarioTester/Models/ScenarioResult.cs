namespace Nop.Plugin.Misc.CheckoutScenarioTester.Models;

/// <summary>
/// Represents the outcome of a shipping scenario
/// </summary>
/// <param name="Quotes">Shipping options returned by the provider</param>
/// <param name="Errors">Errors returned during quote calculation</param>
/// <param name="ExpectationMet">Whether the expectation passed, or null if it could not be evaluated or was omitted</param>
public record ScenarioResult(IReadOnlyList<ScenarioQuote> Quotes, IReadOnlyList<string> Errors, bool? ExpectationMet);
