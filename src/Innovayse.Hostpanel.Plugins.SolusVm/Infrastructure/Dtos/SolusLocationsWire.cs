using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// A page of locations.
/// </summary>
/// <param name="Data">The locations.</param>
/// <param name="Links">The links of the page.</param>
internal sealed record SolusLocationsWire(
    [property: JsonPropertyName("data")] IReadOnlyList<SolusLocationWire>? Data,
    [property: JsonPropertyName("links")] SolusLinksWire? Links);
