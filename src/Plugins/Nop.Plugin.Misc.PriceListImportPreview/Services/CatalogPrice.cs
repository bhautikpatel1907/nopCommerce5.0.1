namespace Nop.Plugin.Misc.PriceListImportPreview.Services;

/// <summary>
/// Identifies the catalog product for a SKU and whether the SKU is ambiguous
/// </summary>
public record CatalogPrice(int Id, bool Ambiguous);