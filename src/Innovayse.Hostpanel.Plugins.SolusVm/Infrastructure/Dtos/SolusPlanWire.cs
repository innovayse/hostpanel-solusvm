using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// A plan resource, with the members the plugin reads.
/// </summary>
/// <param name="Id">The id.</param>
/// <param name="Name">The name.</param>
/// <param name="Params">The size.</param>
/// <param name="IsVisible">Whether the plan is visible to users.</param>
internal sealed record SolusPlanWire(
    [property: JsonPropertyName("id")] int? Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("params")] SolusPlanParamsWire? Params,
    [property: JsonPropertyName("is_visible")] bool? IsVisible);
