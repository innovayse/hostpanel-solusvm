using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// Reads the <c>status</c> word of a server by its exact name, never with <c>Enum.TryParse</c>, which would also take
/// comma lists and numbers.
/// </summary>
public static class SolusStatuses
{
    /// <summary>
    /// The word of a server without a virtual machine.
    /// </summary>
    public const string NotExist = "not exist";

    /// <summary>
    /// The word of a server a task is running on.
    /// </summary>
    public const string Processing = "processing";

    /// <summary>
    /// The word of a running server.
    /// </summary>
    public const string Started = "started";

    /// <summary>
    /// The word of a server that is powered off.
    /// </summary>
    public const string Stopped = "stopped";

    /// <summary>
    /// The word of a server whose compute resource cannot be reached.
    /// </summary>
    public const string Unavailable = "unavailable";

    /// <summary>
    /// Reads a status word.
    /// </summary>
    /// <param name="word">The word, or <see langword="null"/>.</param>
    /// <returns>The status; <see cref="SolusServerStatus.Unknown"/> for any other text.</returns>
    public static SolusServerStatus Read(string? word)
    {
        return word switch
        {
            NotExist => SolusServerStatus.NotExist,
            Processing => SolusServerStatus.Processing,
            Started => SolusServerStatus.Started,
            Stopped => SolusServerStatus.Stopped,
            Unavailable => SolusServerStatus.Unavailable,
            _ => SolusServerStatus.Unknown,
        };
    }
}
