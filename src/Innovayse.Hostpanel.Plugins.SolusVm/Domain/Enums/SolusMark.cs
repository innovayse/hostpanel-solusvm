namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

/// <summary>
/// The marks the plugin keeps about a server in the host's plugin store. The values start at 1 and are never
/// renumbered, and the store key of a mark is written by <see cref="SolusMarkKeys"/>, never from the enum name.
/// </summary>
public enum SolusMark
{
    /// <summary>
    /// The host suspended the server; start, reboot, rebuild and plan change are refused until it is lifted.
    /// </summary>
    Suspended = 1,

    /// <summary>
    /// A reinstall was sent and its end has not been seen, so a repeat never erases the disk a second time.
    /// </summary>
    Reinstalling = 2,
}
