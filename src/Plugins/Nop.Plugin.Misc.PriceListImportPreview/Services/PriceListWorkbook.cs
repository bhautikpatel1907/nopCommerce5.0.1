using ClosedXML.Excel;

namespace Nop.Plugin.Misc.PriceListImportPreview.Services;

/// <summary>
/// Reads the grouped rows in a native price-list workbook and compares them with a read-only snapshot
/// </summary>
public class PriceListWorkbook
{
    #region Fields

    private static readonly string[] _headers =
    [
        "Id", "Name", "Description", "Active", "StartDateUtc", "EndDateUtc", "PriceCalculationType",
        "PriceCalculationValue", "Customers", "CustomerRoles", "Priority"
    ];

    #endregion

    #region Methods

    /// <summary>
    /// Reads one existing price list from an uploaded workbook
    /// </summary>
    public static PriceListWorkbookData Read(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        if (!workbook.TryGetWorksheet("PriceList", out var sheet) || sheet.LastRowUsed()?.RowNumber() > 5002)
            throw new InvalidDataException();

        if (_headers.Where((header, index) => sheet.Cell(1, index + 1).GetString() != header).Any() ||
            !sheet.Cell(2, 1).TryGetValue<int>(out var id) || id <= 0 || sheet.Row(2).OutlineLevel != 0)
            throw new InvalidDataException();

        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 2;
        var items = new List<WorkbookPrice>();
        if (lastRow > 2 && (sheet.Row(3).OutlineLevel == 0 ||
            sheet.Cell(3, 3).GetString() != "Sku" || sheet.Cell(3, 4).GetString() != "ManualPrice"))
            throw new InvalidDataException();

        for (var row = 4; row <= lastRow; row++)
        {
            //native import stops at a blank row, so reject gaps rather than previewing rows it would skip
            if (sheet.Row(row).OutlineLevel == 0 ||
                Enumerable.Range(1, 11).Any(column => column is not (3 or 4) && !sheet.Cell(row, column).IsEmpty()))
                throw new InvalidDataException();

            var skuCell = sheet.Cell(row, 3);
            var priceCell = sheet.Cell(row, 4);
            var sku = skuCell.HasFormula ? string.Empty : skuCell.GetString();
            decimal? price = null;
            var valid = !priceCell.HasFormula && !string.IsNullOrWhiteSpace(sku);
            if (valid && !priceCell.IsEmpty())
            {
                //manual prices must be numeric Excel cells or blank
                valid = priceCell.DataType == XLDataType.Number && priceCell.TryGetValue<decimal>(out var value)
                    && value >= 0 && value <= 99999999999999.9999m && decimal.Round(value, 4) == value;
                if (valid)
                    price = priceCell.GetValue<decimal>();
            }

            items.Add(new WorkbookPrice(row, sku, price, valid));
        }

        var settings = Enumerable.Range(2, 10).Select(column =>
        {
            var cell = sheet.Cell(2, column);
            if (cell.HasFormula)
                throw new InvalidDataException();

            return cell.Value;
        }).ToArray();

        return new PriceListWorkbookData(id, settings, items);
    }

    /// <summary>
    /// Compares proposed manual prices with current price-list entries
    /// </summary>
    public static IReadOnlyList<PriceFinding> Compare(PriceListWorkbookData workbook,
        IReadOnlyDictionary<string, CatalogPrice> catalog, IReadOnlyDictionary<int, decimal?> current)
    {
        var duplicates = workbook.Items.GroupBy(row => row.Sku, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return workbook.Items.Select(row =>
        {
            var known = catalog.TryGetValue(row.Sku, out var product);
            decimal? currentPrice = null;
            var exists = known && current.TryGetValue(product.Id, out currentPrice);
            var issue = !row.Valid ? "InvalidRow" : !known ? "UnknownSku" : product.Ambiguous ? "AmbiguousSku" :
                duplicates.Contains(row.Sku) ? "DuplicateSku" : !exists ? "Added" :
                currentPrice == row.Price ? "Unchanged" : row.Price is null ? "Cleared" : "Changed";

            return new PriceFinding(row.Row, row.Sku, currentPrice, row.Price, issue,
                issue is "Added" or "Changed" && row.Price == 0);
        }).ToArray();
    }

    #endregion
}
