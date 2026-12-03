using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// A page of OS images.
/// </summary>
/// <param name="Data">The images.</param>
/// <param name="Links">The links of the page.</param>
internal sealed record SolusOsImagesWire(
    [property: JsonPropertyName("data")] IReadOnlyList<SolusOsImageWire>? Data,
    [property: JsonPropertyName("links")] SolusLinksWire? Links);
