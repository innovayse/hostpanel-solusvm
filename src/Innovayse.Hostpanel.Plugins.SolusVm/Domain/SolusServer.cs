using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// A virtual server as the plugin reads it from the SolusVM 2 server resource.
/// </summary>
/// <param name="Id">The panel's id of the server, a positive number.</param>
/// <param name="Name">The host name of the server, which the plugin uses as the key of a create.</param>
/// <param name="Description">The description, which carries the service marker the plugin wrote, or <see langword="null"/>.</param>
/// <param name="Status">The <c>status</c> word.</param>
/// <param name="IsProcessing">The <c>is_processing</c> flag: a task is running on the server.</param>
/// <param name="PlanId">The id of the plan, or <see langword="null"/> when the answer names none.</param>
/// <param name="Ipv4Address">The primary IPv4 address, or <see langword="null"/> when none is assigned yet.</param>
/// <param name="Ipv6Address">The primary IPv6 address, or <see langword="null"/> when none is assigned.</param>
/// <param name="MemoryBytes">The memory of the server in bytes, or <see langword="null"/>.</param>
/// <param name="DiskBytes">The disk of the server in bytes (the panel reports GiB), or <see langword="null"/>.</param>
/// <param name="CpuPercent">The processor load 0 to 100, or <see langword="null"/> when the panel gives none in range.</param>
/// <param name="TrafficBytes">The incoming and outgoing traffic the panel counts, in bytes, or <see langword="null"/>.</param>
/// <param name="DiskUsedBytes">The actual size of the disk in bytes, or <see langword="null"/>.</param>
public sealed record SolusServer(
    int Id,
    string Name,
    string? Description,
    SolusServerStatus Status,
    bool IsProcessing,
    int? PlanId,
    string? Ipv4Address,
    string? Ipv6Address,
    long? MemoryBytes,
    long? DiskBytes,
    double? CpuPercent,
    long? TrafficBytes,
    long? DiskUsedBytes)
{
    /// <summary>
    /// Gets the reference the host keeps for the server: its id as text.
    /// </summary>
    public string Reference => SolusIds.Format(Id);

    /// <summary>
    /// Gets whether the server is in no task and in a power state the plugin can act on.
    /// </summary>
    public bool IsSettled => !IsProcessing && Status is SolusServerStatus.Started or SolusServerStatus.Stopped;

    /// <summary>
    /// Gets the power state the host shows.
    /// </summary>
    /// <param name="suspended">Whether the plugin holds the suspended mark of the server.</param>
    /// <returns>The power state, or <see langword="null"/> when the status says nothing about it.</returns>
    public VirtualServerPowerState? PowerStateWhen(bool suspended)
    {
        if (suspended)
        {
            return VirtualServerPowerState.Suspended;
        }

        return Status switch
        {
            SolusServerStatus.Started => VirtualServerPowerState.Running,
            SolusServerStatus.Stopped => VirtualServerPowerState.Stopped,
            _ => null,
        };
    }
}
