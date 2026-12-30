namespace Nop.Plugin.Misc.PriceListImportPreview.Services;

/// <summary>
/// Represents a proposed manual price and its Excel row
/// </summary>
public record WorkbookPrice(int Row, string Sku, decimal? Price, bool Valid);