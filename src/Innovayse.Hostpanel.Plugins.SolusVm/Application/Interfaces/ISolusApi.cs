using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to one SolusVM 2 panel. Every method returns the value, or a clear, final refusal as a
/// <see cref="SolusResult"/>; an answer that leaves the outcome unknown (a rate limit, a server error, any other client
/// error, an answer that is too large or too slow, a change that does not show in time where a pending answer is not
/// allowed) is thrown as a <see cref="Domain.Exceptions.SolusApiException"/>, as is a panel that cannot be reached.
/// </summary>
public interface ISolusApi
{
    /// <summary>
    /// Reads a server.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server, or <c>NotFound</c>.</returns>
    Task<SolusResult<SolusServer>> GetServerAsync(int id, CancellationToken ct);

    /// <summary>
    /// Finds the servers whose host name is exactly a name, reading every page of the panel's search.
    /// </summary>
    /// <param name="name">The host name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every server with that exact name; empty when there is none.</returns>
    Task<SolusResult<IReadOnlyList<SolusServer>>> FindServersByNameAsync(string name, CancellationToken ct);

    /// <summary>
    /// Reads one page of the servers of the panel.
    /// </summary>
    /// <param name="page">The page number, 1 for the first.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page.</returns>
    Task<SolusResult<SolusPage<SolusServer>>> ListServersAsync(int page, CancellationToken ct);

    /// <summary>
    /// Lists the plans, every plan once; the name of a plan is its id as text.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The plans.</returns>
    Task<SolusResult<IReadOnlyList<VirtualServerPlan>>> ListPlansAsync(CancellationToken ct);

    /// <summary>
    /// Lists the OS image versions a server can be created or rebuilt from, every version once.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The images; the id of an image is the id of an OS image version as text.</returns>
    Task<SolusResult<IReadOnlyList<VirtualServerImage>>> ListImagesAsync(CancellationToken ct);

    /// <summary>
    /// Lists the locations, every location once, with the plans each offers.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The locations; the id of a location is its panel id as text.</returns>
    Task<SolusResult<IReadOnlyList<VirtualServerLocation>>> ListLocationsAsync(CancellationToken ct);

    /// <summary>
    /// Creates a server. The panel answers at once and installs the server in a task of its own.
    /// </summary>
    /// <param name="server">What to create.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server as the panel answered it, or the refusal.</returns>
    Task<SolusResult<SolusServer>> CreateServerAsync(SolusNewServer server, CancellationToken ct);

    /// <summary>
    /// Starts a server and waits until the panel shows it started.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <c>Unfinished</c> after the bounded wait, or the refusal.</returns>
    Task<SolusResult> StartAsync(int id, CancellationToken ct);

    /// <summary>
    /// Stops a server and waits until the panel shows it stopped.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="force"><see langword="true"/> to power it off at once, <see langword="false"/> for a clean shutdown.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <c>Unfinished</c> after the bounded wait, or the refusal.</returns>
    Task<SolusResult> StopAsync(int id, bool force, CancellationToken ct);

    /// <summary>
    /// Restarts a server. The panel shows no state that tells a restart has ended, so nothing is waited for.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or the refusal.</returns>
    Task<SolusResult> RestartAsync(int id, CancellationToken ct);

    /// <summary>
    /// Deletes a server and waits until the panel no longer holds it.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <c>Unfinished</c> after the bounded wait, or the refusal.</returns>
    Task<SolusResult> DeleteServerAsync(int id, CancellationToken ct);

    /// <summary>
    /// Moves a server to another plan, keeping its disk, and waits until the panel shows it settled on the plan.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="planId">The id of the plan.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <c>Unfinished</c> after the bounded wait, or the refusal.</returns>
    Task<SolusResult> ResizeAsync(int id, int planId, CancellationToken ct);

    /// <summary>
    /// Reinstalls a server from an OS image version, erasing its disk, and waits until it has settled.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="osVersionId">The id of the OS image version.</param>
    /// <param name="userData">The cloud-init user data, or <see langword="null"/> for none.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or the refusal.</returns>
    Task<SolusResult> ReinstallAsync(int id, int osVersionId, string? userData, CancellationToken ct);

    /// <summary>
    /// Resets the root password of a server. The panel generates the password and answers it.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The generated password, or the refusal.</returns>
    Task<SolusResult<VirtualServerRootPassword>> ResetPasswordAsync(int id, CancellationToken ct);
}
