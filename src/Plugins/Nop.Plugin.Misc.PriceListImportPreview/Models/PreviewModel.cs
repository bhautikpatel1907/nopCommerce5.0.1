using Nop.Plugin.Misc.PriceListImportPreview.Services;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.PriceListImportPreview.Models;

/// <summary>
/// Represents the results of a price-list import preview
/// </summary>
public record PreviewModel : BaseNopModel
{
    public string ListName { get; init; }

    public bool HasSettingsChanges { get; init; }

    public IReadOnlyList<PriceFinding> Findings { get; init; }
}
