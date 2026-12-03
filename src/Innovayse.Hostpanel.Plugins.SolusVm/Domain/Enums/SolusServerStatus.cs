namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

/// <summary>
/// The words of the <c>status</c> member of a SolusVM 2 server, as the API documentation lists them. The values start
/// at 1 and are never renumbered; a word the plugin does not know is <see cref="Unknown"/>.
/// </summary>
public enum SolusServerStatus
{
    /// <summary>
    /// A word the plugin does not know, or no word at all.
    /// </summary>
    Unknown = 1,

    /// <summary>
    /// <c>not exist</c>: the panel has no virtual machine behind the record.
    /// </summary>
    NotExist = 2,

    /// <summary>
    /// <c>processing</c>: a task is running on the server.
    /// </summary>
    Processing = 3,

    /// <summary>
    /// <c>started</c>: the server is running.
    /// </summary>
    Started = 4,

    /// <summary>
    /// <c>stopped</c>: the server is powered off.
    /// </summary>
    Stopped = 5,

    /// <summary>
    /// <c>unavailable</c>: the compute resource of the server cannot be reached.
    /// </summary>
    Unavailable = 6,
}
