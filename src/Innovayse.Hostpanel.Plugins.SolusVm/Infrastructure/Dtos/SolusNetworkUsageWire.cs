using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The <c>usage.network</c> of a server.
/// </summary>
/// <param name="Incoming">The incoming traffic in bytes.</param>
/// <param name="Outgoing">The outgoing traffic in bytes.</param>
internal sealed record SolusNetworkUsageWire(
    [property: JsonPropertyName("incoming")] long? Incoming,
    [property: JsonPropertyName("outgoing")] long? Outgoing);
