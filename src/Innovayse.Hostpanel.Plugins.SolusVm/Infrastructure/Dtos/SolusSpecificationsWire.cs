using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The <c>specifications</c> of a server.
/// </summary>
/// <param name="Disk">The storage capacity in GiB.</param>
/// <param name="Ram">The memory in bytes.</param>
/// <param name="Vcpu">The number of virtual processor cores.</param>
internal sealed record SolusSpecificationsWire(
    [property: JsonPropertyName("disk")] long? Disk,
    [property: JsonPropertyName("ram")] long? Ram,
    [property: JsonPropertyName("vcpu")] int? Vcpu);
