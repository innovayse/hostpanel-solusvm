using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// A page of plans.
/// </summary>
/// <param name="Data">The plans.</param>
/// <param name="Links">The links of the page.</param>
internal sealed record SolusPlansWire(
    [property: JsonPropertyName("data")] IReadOnlyList<SolusPlanWire>? Data,
    [property: JsonPropertyName("links")] SolusLinksWire? Links);
