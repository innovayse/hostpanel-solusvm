using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// One IPv6 range of a server, in <c>ip_addresses.ipv6</c>.
/// </summary>
/// <param name="PrimaryIp">The primary address of the range.</param>
/// <param name="IsPrimary">Whether it is the primary range.</param>
internal sealed record SolusIpv6Wire(
    [property: JsonPropertyName("primary_ip")] string? PrimaryIp,
    [property: JsonPropertyName("is_primary")] bool? IsPrimary);
