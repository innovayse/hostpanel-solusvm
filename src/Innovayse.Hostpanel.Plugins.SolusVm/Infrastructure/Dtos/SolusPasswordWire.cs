using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The <c>data</c> of a root password reset. The password is a secret and is printed masked.
/// </summary>
/// <param name="Password">The password the panel generated. Secret.</param>
internal sealed partial record SolusPasswordWire(
    [property: JsonPropertyName("password"), SecretMember] string? Password);
