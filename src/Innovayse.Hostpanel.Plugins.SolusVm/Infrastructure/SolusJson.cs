using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure;

/// <summary>
/// How the plugin reads and writes the panel's JSON. The options are the plain defaults: member names match exactly,
/// as the Wire records pin them with <c>JsonPropertyName</c>, and a number is read from a number only, never from text,
/// so an answer that only looks like the panel's is not taken for it.
/// </summary>
internal static class SolusJson
{
    /// <summary>
    /// The options every read and write uses.
    /// </summary>
    public static readonly JsonSerializerOptions Options = new();
}
