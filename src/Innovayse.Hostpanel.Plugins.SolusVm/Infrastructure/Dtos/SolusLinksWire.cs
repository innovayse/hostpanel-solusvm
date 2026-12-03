using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The <c>links</c> of a paged answer.
/// </summary>
/// <param name="Next">The URI of the next page, or <see langword="null"/> on the last page; only its presence is read, so the plugin never follows an address an answer names.</param>
internal sealed record SolusLinksWire(
    [property: JsonPropertyName("next")] string? Next);
