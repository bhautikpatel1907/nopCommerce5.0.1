using System.IO.Compression;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.PriceLists;
using Nop.Plugin.Misc.PriceListImportPreview.Models;
using Nop.Plugin.Misc.PriceListImportPreview.Services;
using Nop.Services.Catalog;
using Nop.Services.Localization;
using Nop.Services.PriceLists;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.PriceListImportPreview.Controllers;

/// <summary>
/// Provides the admin preview for a price-list workbook
/// </summary>
[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class PriceListImportPreviewController : BasePluginController
{
    #region Fields

    protected readonly ILocalizationService _localizationService;
    protected readonly IPriceListService _priceListService;
    protected readonly IProductService _productService;

    #endregion

    #region Ctor

    public PriceListImportPreviewController(ILocalizationService localizationService,
        IPriceListService priceListService,
        IProductService productService)
    {
        _localizationService = localizationService;
        _priceListService = priceListService;
        _productService = productService;
    }

    #endregion

    #region Utilities

    protected virtual IActionResult Render(PreviewModel model)
    {
        return View("~/Plugins/Misc.PriceListImportPreview/Views/Configure.cshtml", model);
    }

    protected virtual async Task<IActionResult> ShowErrorAsync(string key)
    {
        ModelState.AddModelError(string.Empty, await _localizationService.GetResourceAsync(key));
        return Render(new PreviewModel());
    }

    /// <summary>
    /// Checks whether list settings or assignments differ from the uploaded workbook
    /// </summary>
    protected virtual async Task<bool> HasSettingsChangesAsync(PriceListWorkbookData workbook,
        PriceList list)
    {
        var settings = workbook.Settings;

        // Compare scalar values first so assignment queries are only needed when they match.
        if (settings[0].ToString() != (list.Name ?? string.Empty) ||
            settings[1].ToString() != (list.Description ?? string.Empty) ||
            !settings[2].TryConvert(out bool active) || active != list.Active ||
            !MatchesDate(settings[3], list.StartDateUtc) ||
            !MatchesDate(settings[4], list.EndDateUtc) ||
            !await MatchesPriceCalculationAsync(settings[5], settings[6], list) ||
            !int.TryParse(settings[9].ToString(), out var priority) || priority != list.Priority)
            return true;

        // Customer and role assignments are part of the export, so report differences here too.
        var customers = await _priceListService.GetPriceListCustomersByPriceListIdAsync(list.Id);
        var roles = await _priceListService.GetCustomerRoleIdsAsync(list);

        return !MatchesIds(settings[7], customers.Select(customer => customer.CustomerId)) ||
            !MatchesIds(settings[8], roles);
    }

    /// <summary>
    /// Checks the calculation type and value saved in the workbook
    /// </summary>
    protected virtual async Task<bool> MatchesPriceCalculationAsync(XLCellValue calculationTypeValue,
        XLCellValue calculationValue, PriceList list)
    {
        var localizedType = await _localizationService.GetLocalizedEnumAsync(list.PriceCalculationType);
        var typeMatches = calculationTypeValue.ToString() == localizedType ||
            int.TryParse(calculationTypeValue.ToString(), out var typeId) && typeId == list.PriceCalculationTypeId;

        return typeMatches && decimal.TryParse(calculationValue.ToString(), out var value) &&
            value == list.PriceCalculationValue;
    }

    protected virtual bool MatchesDate(XLCellValue value, DateTime? current)
    {
        return string.IsNullOrWhiteSpace(value.ToString()) ? !current.HasValue :
            DateTime.TryParse(value.ToString(), out var date) && current == date;
    }

    protected virtual bool MatchesIds(XLCellValue value, IEnumerable<int> current)
    {
        return value.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.Ordinal).SetEquals(current.Select(id => id.ToString()));
    }

    /// <summary>
    /// Checks whether the uploaded file is a supported Excel workbook
    /// </summary>
    protected virtual bool IsValidWorkbookUpload(IFormFile workbook)
    {
        return workbook is not null && workbook.Length is > 0 and <= 5 * 1024 * 1024 &&
            Path.GetExtension(workbook.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Reads the workbook after checking its compressed archive size
    /// </summary>
    protected virtual async Task<PriceListWorkbookData> ReadWorkbookAsync(IFormFile workbook)
    {
        await using var stream = workbook.OpenReadStream();

        // Reject unusually large archives before the spreadsheet library expands them in memory.
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true))
        {
            if (archive.Entries.Count > 128 || archive.Entries.Sum(entry => entry.Length) > 20 * 1024 * 1024)
                throw new InvalidDataException();
        }

        stream.Position = 0;
        return PriceListWorkbook.Read(stream);
    }

    /// <summary>
    /// Loads matching products in batches and indexes them by SKU
    /// </summary>
    protected virtual async Task<IReadOnlyDictionary<string, CatalogPrice>> GetCatalogBySkuAsync(
        PriceListWorkbookData workbook)
    {
        var skus = workbook.Items.Where(item => item.Valid).Select(item => item.Sku)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var products = new List<Product>();

        // Batch SKU lookups to keep service calls bounded for larger workbooks.
        foreach (var batch in skus.Chunk(500))
            products.AddRange(await _productService.GetProductsBySkuAsync(batch));

        return products.GroupBy(product => product.Sku, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key,
                group => new CatalogPrice(group.First().Id, group.Count() > 1),
                StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Loads the current manual prices for a price list
    /// </summary>
    protected virtual async Task<IReadOnlyDictionary<int, decimal?>> GetCurrentPricesAsync(int priceListId)
    {
        var items = await _priceListService.GetPriceListItemsByPriceListIdAsync(priceListId);

        return items.GroupBy(item => item.ProductId)
            .ToDictionary(group => group.Key, group => group.First().ManualPrice);
    }

    /// <summary>
    /// Creates the preview model from the uploaded workbook and current catalog data
    /// </summary>
    protected virtual async Task<PreviewModel> PreparePreviewModelAsync(PriceListWorkbookData workbook,
        PriceList list)
    {
        var catalog = await GetCatalogBySkuAsync(workbook);
        var currentPrices = await GetCurrentPricesAsync(list.Id);

        return new PreviewModel
        {
            ListName = list.Name,
            HasSettingsChanges = await HasSettingsChangesAsync(workbook, list),
            Findings = PriceListWorkbook.Compare(workbook, catalog, currentPrices)
        };
    }

    #endregion

    #region Methods

    [HttpGet]
    [CheckPermission(StandardPermission.Catalog.PRICE_LISTS_IMPORT_EXPORT)]
    public virtual IActionResult Configure()
    {
        return Render(new PreviewModel());
    }

    [HttpPost]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [CheckPermission(StandardPermission.Catalog.PRICE_LISTS_IMPORT_EXPORT)]
    public virtual async Task<IActionResult> Configure(IFormFile workbook)
    {
        if (!IsValidWorkbookUpload(workbook))
            return await ShowErrorAsync("Plugins.Misc.PriceListImportPreview.Errors.Upload");

        PriceListWorkbookData data;
        try
        {
            data = await ReadWorkbookAsync(workbook);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException or InvalidOperationException
            or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException or System.Xml.XmlException)
        {
            return await ShowErrorAsync("Plugins.Misc.PriceListImportPreview.Errors.Workbook");
        }

        var list = await _priceListService.GetPriceListByIdAsync(data.Id);
        if (list is null)
            return await ShowErrorAsync("Plugins.Misc.PriceListImportPreview.Errors.ListMissing");

        return Render(await PreparePreviewModelAsync(data, list));
    }

    #endregion
}
