using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The body of a reinstall.
/// </summary>
/// <param name="Os">The id of the OS image version.</param>
/// <param name="UserData">The cloud-init user data; left out when <see langword="null"/>.</param>
internal sealed record SolusReinstallWire(
    [property: JsonPropertyName("os")] int Os,
    [property: JsonPropertyName("user_data")] [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? UserData);
