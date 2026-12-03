using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The body of a stop or a restart.
/// </summary>
/// <param name="Force"><see langword="true"/> to power off at once instead of a clean shutdown.</param>
internal sealed record SolusStopWire(
    [property: JsonPropertyName("force")] bool Force);
