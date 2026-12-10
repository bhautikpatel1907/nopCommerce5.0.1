namespace Nop.Plugin.Misc.PriceListImportPreview.Services;

/// <summary>
/// Represents the comparison result for a workbook row
/// </summary>
public record PriceFinding(int Row, string Sku, decimal? CurrentPrice, decimal? ProposedPrice, string Status, bool ExplicitZero);