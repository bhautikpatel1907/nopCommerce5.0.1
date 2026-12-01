namespace Nop.Plugin.Misc.CheckoutScenarioTester.Models;

/// <summary>
/// Represents a shipping method and its quoted rate
/// </summary>
/// <param name="Name">Shipping method name</param>
/// <param name="Rate">Quoted shipping rate</param>
public record ScenarioQuote(string Name, decimal Rate);
