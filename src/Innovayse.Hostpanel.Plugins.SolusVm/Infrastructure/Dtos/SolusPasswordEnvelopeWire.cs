using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The answer of <c>POST /servers/{id}/reset_password</c>.
/// </summary>
/// <param name="Data">The generated password.</param>
internal sealed record SolusPasswordEnvelopeWire(
    [property: JsonPropertyName("data")] SolusPasswordWire? Data);
