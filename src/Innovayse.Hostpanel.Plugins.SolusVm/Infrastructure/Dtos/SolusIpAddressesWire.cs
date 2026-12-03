using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The <c>ip_addresses</c> of a server.
/// </summary>
/// <param name="Ipv4">The IPv4 addresses.</param>
/// <param name="Ipv6">The IPv6 ranges.</param>
internal sealed record SolusIpAddressesWire(
    [property: JsonPropertyName("ipv4")] IReadOnlyList<SolusIpv4Wire>? Ipv4,
    [property: JsonPropertyName("ipv6")] IReadOnlyList<SolusIpv6Wire>? Ipv6);
