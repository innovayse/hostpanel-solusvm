using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// One version of an OS image, the thing a server is installed from.
/// </summary>
/// <param name="Id">The id of the version.</param>
/// <param name="Version">The version text.</param>
/// <param name="IsVisible">Whether the version is visible to users.</param>
internal sealed record SolusOsImageVersionWire(
    [property: JsonPropertyName("id")] int? Id,
    [property: JsonPropertyName("version")] string? Version,
    [property: JsonPropertyName("is_visible")] bool? IsVisible);
