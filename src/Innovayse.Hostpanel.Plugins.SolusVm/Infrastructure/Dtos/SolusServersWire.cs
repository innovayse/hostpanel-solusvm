using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// A page of servers.
/// </summary>
/// <param name="Data">The servers.</param>
/// <param name="Links">The links of the page.</param>
internal sealed record SolusServersWire(
    [property: JsonPropertyName("data")] IReadOnlyList<SolusServerWire>? Data,
    [property: JsonPropertyName("links")] SolusLinksWire? Links);
