using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// A reference to another resource inside an answer: a plan of a server, or a plan a location offers.
/// </summary>
/// <param name="Id">The id, or <see langword="null"/> when absent.</param>
/// <param name="Name">The name, or <see langword="null"/>.</param>
internal sealed record SolusRefWire(
    [property: JsonPropertyName("id")] int? Id,
    [property: JsonPropertyName("name")] string? Name);
