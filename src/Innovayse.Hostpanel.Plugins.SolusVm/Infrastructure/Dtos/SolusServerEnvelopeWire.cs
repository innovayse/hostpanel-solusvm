using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// An answer that holds one server in <c>data</c>.
/// </summary>
/// <param name="Data">The server.</param>
internal sealed record SolusServerEnvelopeWire(
    [property: JsonPropertyName("data")] SolusServerWire? Data);
