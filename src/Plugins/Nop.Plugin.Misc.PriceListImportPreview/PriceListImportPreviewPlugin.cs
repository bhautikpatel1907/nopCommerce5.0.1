using Nop.Services.Common;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Plugins;

namespace Nop.Plugin.Misc.PriceListImportPreview;

/// <summary>
/// Represents the price list import preview plugin
/// </summary>
public class PriceListImportPreviewPlugin : BasePlugin, IMiscPlugin
{
    #region Fields

    protected readonly ILocalizationService _localizationService;
    protected readonly IWebHelper _webHelper;

    #endregion

    #region Ctor

    public PriceListImportPreviewPlugin(ILocalizationService localizationService,
        IWebHelper webHelper)
    {
        _localizationService = localizationService;
        _webHelper = webHelper;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets the configuration page URL
    /// </summary>
    public override string GetConfigurationPageUrl()
    {
        return $"{_webHelper.GetStoreLocation()}Admin/PriceListImportPreview/Configure";
    }

    /// <summary>
    /// Registers the locale resources and installs the plugin
    /// </summary>
    public override async Task InstallAsync()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Misc.PriceListImportPreview.Configuration.Title"] = "Price List Import Preview",
            ["Plugins.Misc.PriceListImportPreview.Instructions"] = "Review proposed manual-price changes for one existing price list. This preview does not import data. Use the native Price Lists page to import after reviewing your file.",
            ["Plugins.Misc.PriceListImportPreview.Fields.Workbook"] = "Price list workbook",
            ["Plugins.Misc.PriceListImportPreview.Fields.Workbook.Hint"] = "Upload a native nopCommerce price-list export (.xlsx), up to 5 MB and 5,000 product rows.",
            ["Plugins.Misc.PriceListImportPreview.Buttons.Preview"] = "Preview changes",
            ["Plugins.Misc.PriceListImportPreview.Errors.Upload"] = "Select an Excel workbook (.xlsx) up to 5 MB.",
            ["Plugins.Misc.PriceListImportPreview.Errors.Workbook"] = "Use a native nopCommerce export containing one existing price list. Keep the original headers and row groups and remove empty gaps between product rows.",
            ["Plugins.Misc.PriceListImportPreview.Errors.ListMissing"] = "The price list ID in this workbook was not found in this store.",
            ["Plugins.Misc.PriceListImportPreview.Results.Changed"] = "Price changed",
            ["Plugins.Misc.PriceListImportPreview.Results.Cleared"] = "Manual price cleared",
            ["Plugins.Misc.PriceListImportPreview.Results.Added"] = "Item added",
            ["Plugins.Misc.PriceListImportPreview.Results.Unchanged"] = "Unchanged",
            ["Plugins.Misc.PriceListImportPreview.Results.UnknownSku"] = "Unknown SKU. Native import would reject this workbook.",
            ["Plugins.Misc.PriceListImportPreview.Results.AmbiguousSku"] = "More than one product uses this SKU.",
            ["Plugins.Misc.PriceListImportPreview.Results.DuplicateSku"] = "SKU appears more than once in the workbook.",
            ["Plugins.Misc.PriceListImportPreview.Results.InvalidRow"] = "Enter a SKU and a non-negative numeric price with up to four decimal places, or leave the price blank. Formulas are unsupported.",
            ["Plugins.Misc.PriceListImportPreview.Results.ExplicitZero"] = "Explicit zero price",
            ["Plugins.Misc.PriceListImportPreview.Results.SettingsChanged"] = "Price-list settings or assignments differ from the current list. The preview covers item prices only. Review the list-level values before importing.",
            ["Plugins.Misc.PriceListImportPreview.Results.Empty"] = "The workbook contains no product rows.",
            ["Plugins.Misc.PriceListImportPreview.Results.Blank"] = "Blank",
            ["Plugins.Misc.PriceListImportPreview.Results.Filter"] = "Filter by finding",
            ["Plugins.Misc.PriceListImportPreview.Results.All"] = "All findings",
            ["Plugins.Misc.PriceListImportPreview.Columns.Row"] = "Excel row",
            ["Plugins.Misc.PriceListImportPreview.Columns.Sku"] = "SKU",
            ["Plugins.Misc.PriceListImportPreview.Columns.Current"] = "Current manual price",
            ["Plugins.Misc.PriceListImportPreview.Columns.Proposed"] = "Proposed manual price",
            ["Plugins.Misc.PriceListImportPreview.Columns.Difference"] = "Difference",
            ["Plugins.Misc.PriceListImportPreview.Columns.Finding"] = "Finding",
        });

        await base.InstallAsync();
    }

    /// <summary>
    /// Removes the locale resources and uninstalls the plugin
    /// </summary>
    public override async Task UninstallAsync()
    {
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Misc.PriceListImportPreview");
        await base.UninstallAsync();
    }

    #endregion
}
