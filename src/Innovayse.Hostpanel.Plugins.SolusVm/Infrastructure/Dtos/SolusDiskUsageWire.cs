using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The <c>usage.disk</c> of a server.
/// </summary>
/// <param name="ActualSize">The actual disk size in bytes.</param>
internal sealed record SolusDiskUsageWire(
    [property: JsonPropertyName("actual_size")] long? ActualSize);
