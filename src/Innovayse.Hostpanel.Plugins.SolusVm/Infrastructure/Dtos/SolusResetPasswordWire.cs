using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The body of a root password reset.
/// </summary>
/// <param name="SendPasswordToCurrentUser">Whether the panel also mails the password to the token's user; always <see langword="false"/>.</param>
internal sealed record SolusResetPasswordWire(
    [property: JsonPropertyName("send_password_to_current_user")] bool SendPasswordToCurrentUser);
