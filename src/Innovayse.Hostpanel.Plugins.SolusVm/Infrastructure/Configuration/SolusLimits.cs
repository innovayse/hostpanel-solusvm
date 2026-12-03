namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;

/// <summary>
/// How much of an answer the plugin reads and for how long. An answer larger than the size limit, or not complete when
/// the deadline passes, is thrown, so a slow or endless panel cannot hold a worker.
/// </summary>
/// <param name="Deadline">The longest the headers, and again the body, of one call may take.</param>
/// <param name="MaxBodyBytes">The most bytes of an answer the plugin reads.</param>
/// <param name="MaxPages">The most pages one listing reads, so a panel whose links never end cannot hold a worker.</param>
internal sealed record SolusLimits(TimeSpan Deadline, int MaxBodyBytes, int MaxPages)
{
    /// <summary>
    /// The seconds a call may take.
    /// </summary>
    private const int DeadlineSeconds = 30;

    /// <summary>
    /// The size of an answer the plugin reads at most, in bytes (8 MiB; a page of servers repeats large nested objects).
    /// </summary>
    private const int BodyBytes = 8 * 1024 * 1024;

    /// <summary>
    /// The most pages of one listing.
    /// </summary>
    private const int Pages = 200;

    /// <summary>
    /// Gets the limits a provider uses.
    /// </summary>
    public static SolusLimits Default { get; } = new(TimeSpan.FromSeconds(DeadlineSeconds), BodyBytes, Pages);
}
