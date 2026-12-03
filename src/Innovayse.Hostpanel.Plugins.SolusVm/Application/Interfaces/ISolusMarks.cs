using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Application.Interfaces;

/// <summary>
/// The marks the plugin keeps about a server, outside the panel, in the host's plugin store, which only this plugin
/// writes. A store that cannot be reached throws, so the host retries.
/// </summary>
public interface ISolusMarks
{
    /// <summary>
    /// Tells whether a mark is set on a server.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the mark is set.</returns>
    Task<bool> IsSetAsync(int id, SolusMark mark, CancellationToken ct);

    /// <summary>
    /// Sets or clears a mark; setting a set mark and clearing an absent one change nothing.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="present"><see langword="true"/> to set the mark, <see langword="false"/> to clear it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the store holds the new state.</returns>
    Task SetAsync(int id, SolusMark mark, bool present, CancellationToken ct);

    /// <summary>
    /// Clears every mark of a server that has been deleted.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the store holds no mark of the server.</returns>
    Task ClearAsync(int id, CancellationToken ct);
}
