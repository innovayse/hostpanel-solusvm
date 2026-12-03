using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// A location resource, with the members the plugin reads.
/// </summary>
/// <param name="Id">The id.</param>
/// <param name="Name">The name.</param>
/// <param name="IsVisible">Whether the location is visible to users.</param>
/// <param name="AvailablePlans">The plans the location offers.</param>
internal sealed record SolusLocationWire(
    [property: JsonPropertyName("id")] int? Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("is_visible")] bool? IsVisible,
    [property: JsonPropertyName("available_plans")] IReadOnlyList<SolusRefWire>? AvailablePlans);
