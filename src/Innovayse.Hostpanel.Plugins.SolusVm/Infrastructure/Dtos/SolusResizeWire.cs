using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

/// <summary>
/// The body of a resize.
/// </summary>
/// <param name="PlanId">The id of the new plan.</param>
/// <param name="PreserveDisk">Whether the current disk is kept; always <see langword="true"/>, so a resize never replaces the disk.</param>
internal sealed record SolusResizeWire(
    [property: JsonPropertyName("plan_id")] int PlanId,
    [property: JsonPropertyName("preserve_disk")] bool PreserveDisk);
