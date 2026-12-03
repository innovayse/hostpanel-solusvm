using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The <c>usage</c> of a server.
/// </summary>
/// <param name="Cpu">The processor usage; the documentation names no unit.</param>
/// <param name="Network">The traffic.</param>
/// <param name="Disk">The disk usage.</param>
internal sealed record SolusUsageWire(
    [property: JsonPropertyName("cpu")] double? Cpu,
    [property: JsonPropertyName("network")] SolusNetworkUsageWire? Network,
    [property: JsonPropertyName("disk")] SolusDiskUsageWire? Disk);
