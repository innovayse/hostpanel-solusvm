using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The body of <c>POST /servers</c> (<c>ServerCreateRequest</c>) with the members the plugin sends. The password is a
/// secret and is printed masked.
/// </summary>
/// <param name="Name">The host name.</param>
/// <param name="Description">The service marker.</param>
/// <param name="Password">The root password. Secret.</param>
/// <param name="Plan">The id of the plan.</param>
/// <param name="Location">The id of the location.</param>
/// <param name="Os">The id of the OS image version.</param>
/// <param name="UserData">The cloud-init user data; left out when <see langword="null"/>.</param>
internal sealed partial record SolusCreateServerWire(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("password"), SecretMember] string Password,
    [property: JsonPropertyName("plan")] int Plan,
    [property: JsonPropertyName("location")] int Location,
    [property: JsonPropertyName("os")] int Os,
    [property: JsonPropertyName("user_data")] [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? UserData);
