using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// One IPv4 address of a server, in <c>ip_addresses.ipv4</c>.
/// </summary>
/// <param name="Ip">The address.</param>
/// <param name="IsPrimary">Whether it is the primary address.</param>
internal sealed record SolusIpv4Wire(
    [property: JsonPropertyName("ip")] string? Ip,
    [property: JsonPropertyName("is_primary")] bool? IsPrimary);
