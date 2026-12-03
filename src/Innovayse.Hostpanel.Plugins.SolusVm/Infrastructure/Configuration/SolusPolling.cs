namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;

/// <summary>
/// How long the plugin waits for a change of state. A wait reads the server, then again every
/// <see cref="IntervalSeconds"/> seconds, until the change shows or the time is up, measured on the clock the plugin was
/// given, reads included.
/// </summary>
public static class SolusPolling
{
    /// <summary>
    /// The seconds between two reads of a server that is changing.
    /// </summary>
    public const int IntervalSeconds = 3;

    /// <summary>
    /// The seconds the wait for a power change, a plan change or a delete lasts at most.
    /// </summary>
    public const int ChangeSeconds = 90;

    /// <summary>
    /// The seconds the wait for a reinstall lasts at most.
    /// </summary>
    public const int ReinstallSeconds = 180;

    /// <summary>
    /// Gets the pause between two reads of a server that is changing.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(IntervalSeconds);

    /// <summary>
    /// Gets the longest the wait for a power change, a plan change or a delete lasts.
    /// </summary>
    public static readonly TimeSpan ChangeWait = TimeSpan.FromSeconds(ChangeSeconds);

    /// <summary>
    /// Gets the longest the wait for a reinstall lasts.
    /// </summary>
    public static readonly TimeSpan ReinstallWait = TimeSpan.FromSeconds(ReinstallSeconds);
}
