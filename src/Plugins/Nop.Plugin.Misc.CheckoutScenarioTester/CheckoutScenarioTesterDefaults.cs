namespace Nop.Plugin.Misc.CheckoutScenarioTester;

/// <summary>
/// Represents defaults used by the checkout scenario tester
/// </summary>
public static class CheckoutScenarioTesterDefaults
{
    /// <summary>
    /// Gets the plugin system name
    /// </summary>
    public static string SystemName => "Misc.CheckoutScenarioTester";

    /// <summary>
    /// Gets the system name of the supported shipping provider
    /// </summary>
    public static string ShippingProviderSystemName => "Shipping.FixedByWeightByTotal";
}
