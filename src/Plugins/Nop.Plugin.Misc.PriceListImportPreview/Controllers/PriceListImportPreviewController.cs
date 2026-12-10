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
    /// Checks list-level settings and assignments so unsupported changes are visible
    /// </summary>
    protected virtual async Task<bool> HasSettingsChangesAsync(PriceListWorkbookData workbook,
        PriceList list)
    {
        var settings = workbook.Settings;
        var calculationType = await _localizationService.GetLocalizedEnumAsync(list.PriceCalculationType);
        var customers = await _priceListService.GetPriceListCustomersByPriceListIdAsync(list.Id);
        var roles = await _priceListService.GetCustomerRoleIdsAsync(list);
        return settings[0].ToString() != (list.Name ?? string.Empty) ||
            settings[1].ToString() != (list.Description ?? string.Empty) ||
            !settings[2].TryConvert(out bool active) || active != list.Active ||
            !MatchesDate(settings[3], list.StartDateUtc) || !MatchesDate(settings[4], list.EndDateUtc) ||
            !(settings[5].ToString() == calculationType ||
                int.TryParse(settings[5].ToString(), out var typeId) && typeId == list.PriceCalculationTypeId) ||
            !decimal.TryParse(settings[6].ToString(), out var value) || value != list.PriceCalculationValue ||
            !MatchesIds(settings[7], customers.Select(customer => customer.CustomerId)) ||
            !MatchesIds(settings[8], roles) ||
            !int.TryParse(settings[9].ToString(), out var priority) || priority != list.Priority;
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
        if (workbook is null || workbook.Length is <= 0 or > 5 * 1024 * 1024 ||
            !Path.GetExtension(workbook.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            return await ShowErrorAsync("Plugins.Misc.PriceListImportPreview.Errors.Upload");

        PriceListWorkbookData data;
        try
        {
            await using var stream = workbook.OpenReadStream();

            //limit the expanded workbook before handing it to ClosedXML
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true))
            {
                if (archive.Entries.Count > 128 || archive.Entries.Sum(entry => entry.Length) > 20 * 1024 * 1024)
                    throw new InvalidDataException();
            }

            stream.Position = 0;
            data = PriceListWorkbook.Read(stream);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException or InvalidOperationException
            or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException or System.Xml.XmlException)
        {
            return await ShowErrorAsync("Plugins.Misc.PriceListImportPreview.Errors.Workbook");
        }

        var list = await _priceListService.GetPriceListByIdAsync(data.Id);
        if (list is null)
            return await ShowErrorAsync("Plugins.Misc.PriceListImportPreview.Errors.ListMissing");

        var skus = data.Items.Where(item => item.Valid).Select(item => item.Sku)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var products = new List<Product>();
        foreach (var batch in skus.Chunk(500))
            products.AddRange(await _productService.GetProductsBySkuAsync(batch));
        var catalog = products.GroupBy(product => product.Sku, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => new CatalogPrice(group.First().Id, group.Count() > 1), StringComparer.OrdinalIgnoreCase);
        var existingItems = await _priceListService.GetPriceListItemsByPriceListIdAsync(list.Id);
        var current = existingItems.GroupBy(item => item.ProductId)
            .ToDictionary(group => group.Key, group => group.First().ManualPrice);

        return Render(new PreviewModel
        {
            ListName = list.Name,
            HasSettingsChanges = await HasSettingsChangesAsync(data, list),
            Findings = PriceListWorkbook.Compare(data, catalog, current)
        });
    }

    #endregion
}
