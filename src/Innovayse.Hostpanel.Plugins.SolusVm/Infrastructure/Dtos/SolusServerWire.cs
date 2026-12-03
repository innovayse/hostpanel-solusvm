using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// A server resource (<c>ComputeResourceVm</c>), with the members the plugin reads.
/// </summary>
/// <param name="Id">The id of the server.</param>
/// <param name="Name">The host name.</param>
/// <param name="Description">The description, which carries the service marker.</param>
/// <param name="Status">The status word.</param>
/// <param name="IsProcessing">Whether a task is running on the server.</param>
/// <param name="Specifications">The size of the server.</param>
/// <param name="IpAddresses">The addresses.</param>
/// <param name="Plan">The plan.</param>
/// <param name="Usage">The usage figures.</param>
internal sealed record SolusServerWire(
    [property: JsonPropertyName("id")] int? Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("is_processing")] bool? IsProcessing,
    [property: JsonPropertyName("specifications")] SolusSpecificationsWire? Specifications,
    [property: JsonPropertyName("ip_addresses")] SolusIpAddressesWire? IpAddresses,
    [property: JsonPropertyName("plan")] SolusRefWire? Plan,
    [property: JsonPropertyName("usage")] SolusUsageWire? Usage);
