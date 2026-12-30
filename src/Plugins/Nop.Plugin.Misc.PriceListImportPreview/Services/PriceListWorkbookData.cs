using ClosedXML.Excel;

namespace Nop.Plugin.Misc.PriceListImportPreview.Services;

/// <summary>
/// Represents the list settings and items read from a native workbook
/// </summary>
public record PriceListWorkbookData(int Id, IReadOnlyList<XLCellValue> Settings, IReadOnlyList<WorkbookPrice> Items);