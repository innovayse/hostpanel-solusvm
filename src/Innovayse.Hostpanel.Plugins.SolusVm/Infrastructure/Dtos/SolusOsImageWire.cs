using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// An OS image resource with its versions.
/// </summary>
/// <param name="Id">The id of the image.</param>
/// <param name="Name">The name of the image.</param>
/// <param name="Versions">The versions.</param>
/// <param name="IsVisible">Whether the image is visible to users.</param>
internal sealed record SolusOsImageWire(
    [property: JsonPropertyName("id")] int? Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("versions")] IReadOnlyList<SolusOsImageVersionWire>? Versions,
    [property: JsonPropertyName("is_visible")] bool? IsVisible);
