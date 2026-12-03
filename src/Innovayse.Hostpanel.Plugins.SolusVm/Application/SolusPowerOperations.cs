using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.SolusVm.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Application;

/// <summary>
/// Start, stop, power off, restart, suspend and unsuspend. Every operation reads the server first and acts only when its state is
/// not already the wanted one, so a repeat is a success. The suspension is the plugin's own mark plus a forced power
/// off: the panel's <c>suspend</c> call saves the memory state of a running server (a pause), which is not the
/// administrative lock the host means, so it is not used. The mark is set before the power off, so a start between the
/// two steps is refused.
/// </summary>
internal sealed class SolusPowerOperations
{
    /// <summary>
    /// Structured logger; it receives only service ids.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// The marks of the servers, which say whether one is suspended.
    /// </summary>
    private readonly ISolusMarks _marks;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    /// <param name="marks">The marks of the servers.</param>
    public SolusPowerOperations(ILogger logger, ISolusMarks marks)
    {
        _logger = logger;
        _marks = marks;
    }

    /// <summary>
    /// Starts a server.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a running server, <c>AccessDenied</c> for a suspended one, otherwise the outcome.</returns>
    /// <exception cref="SolusApiException">The outcome is unknown, or the server is processing a task.</exception>
    public async Task<PanelActionResult> StartAsync(ISolusApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await SolusServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return SolusServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (await _marks.IsSetAsync(server.Id, SolusMark.Suspended, ct))
        {
            return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
        }

        if (server.Status == SolusServerStatus.Started && !server.IsProcessing)
        {
            return PanelActionResult.AlreadyDone();
        }

        SolusServerAccess.RequireSettled(server);
        var started = await api.StartAsync(server.Id, ct);
        if (started.Failure is null)
        {
            _logger.LogInformation("SolusVM server of service {ServiceId} started.", service.ServiceId);
        }

        return SolusServerAccess.ActionFor(started, PanelActionResult.Done());
    }

    /// <summary>
    /// Stops a server with a clean shutdown.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a stopped server, otherwise the outcome.</returns>
    /// <exception cref="SolusApiException">The outcome is unknown, or the server is processing a task.</exception>
    public Task<PanelActionResult> StopAsync(ISolusApi api, PanelService service, CancellationToken ct)
    {
        return StopCoreAsync(api, service, false, ct);
    }

    /// <summary>
    /// Powers a server off at once, without asking the guest (<c>force</c> true).
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a stopped server, otherwise the outcome.</returns>
    /// <exception cref="SolusApiException">The outcome is unknown, or the server is processing a task.</exception>
    public Task<PanelActionResult> PowerOffAsync(ISolusApi api, PanelService service, CancellationToken ct)
    {
        return StopCoreAsync(api, service, true, ct);
    }

    /// <summary>
    /// Reads the server and sends the stop action only when it is not already stopped.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="force"><see langword="true"/> to cut the power, <see langword="false"/> for a clean shutdown.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a stopped server, otherwise the outcome.</returns>
    /// <exception cref="SolusApiException">The outcome is unknown, or the server is processing a task.</exception>
    private async Task<PanelActionResult> StopCoreAsync(ISolusApi api, PanelService service, bool force, CancellationToken ct)
    {
        var loaded = await SolusServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return SolusServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (server.Status == SolusServerStatus.Stopped && !server.IsProcessing)
        {
            return PanelActionResult.AlreadyDone();
        }

        SolusServerAccess.RequireSettled(server);
        var stopped = await api.StopAsync(server.Id, force, ct);
        if (stopped.Failure is null)
        {
            _logger.LogInformation(
                force ? "SolusVM server of service {ServiceId} powered off." : "SolusVM server of service {ServiceId} stopped.",
                service.ServiceId);
        }

        return SolusServerAccess.ActionFor(stopped, PanelActionResult.Done());
    }

    /// <summary>
    /// Restarts a server.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AccessDenied</c> for a suspended server, <c>Other</c> for a stopped one, otherwise the outcome.</returns>
    /// <exception cref="SolusApiException">The outcome is unknown, or the server is processing a task.</exception>
    public async Task<PanelActionResult> RebootAsync(ISolusApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await SolusServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return SolusServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (await _marks.IsSetAsync(server.Id, SolusMark.Suspended, ct))
        {
            return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
        }

        SolusServerAccess.RequireSettled(server);
        if (server.Status == SolusServerStatus.Stopped)
        {
            return PanelActionResult.Refused(PanelRefusalReason.Other);
        }

        var restarted = await api.RestartAsync(server.Id, ct);
        if (restarted.Failure is null)
        {
            _logger.LogInformation("SolusVM server of service {ServiceId} restarted.", service.ServiceId);
        }

        return SolusServerAccess.ActionFor(restarted, PanelActionResult.Done());
    }

    /// <summary>
    /// Suspends a server: marks it, then powers it off at once.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a marked server that is off, otherwise the outcome.</returns>
    /// <exception cref="SolusApiException">The outcome is unknown, or the server is processing a task.</exception>
    public async Task<PanelActionResult> SuspendAsync(ISolusApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await SolusServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return SolusServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        var changed = false;
        if (!await _marks.IsSetAsync(server.Id, SolusMark.Suspended, ct))
        {
            await _marks.SetAsync(server.Id, SolusMark.Suspended, true, ct);
            changed = true;
        }

        if (server.Status != SolusServerStatus.Stopped || server.IsProcessing)
        {
            SolusServerAccess.RequireSettled(server);
            var stopped = await api.StopAsync(server.Id, true, ct);
            if (stopped.Failure is { } notStopped)
            {
                return SolusServerAccess.ActionFor(notStopped);
            }

            changed = true;
        }

        if (changed)
        {
            _logger.LogInformation("SolusVM server of service {ServiceId} suspended.", service.ServiceId);
        }

        return changed ? PanelActionResult.Done() : PanelActionResult.AlreadyDone();
    }

    /// <summary>
    /// Lifts a suspension by clearing the mark. The server stays off until the host starts it.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a server that is not marked, otherwise <c>Succeeded</c>.</returns>
    /// <exception cref="SolusApiException">The outcome is unknown.</exception>
    public async Task<PanelActionResult> UnsuspendAsync(ISolusApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await SolusServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return SolusServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (!await _marks.IsSetAsync(server.Id, SolusMark.Suspended, ct))
        {
            return PanelActionResult.AlreadyDone();
        }

        await _marks.SetAsync(server.Id, SolusMark.Suspended, false, ct);
        _logger.LogInformation("SolusVM server of service {ServiceId} unsuspended.", service.ServiceId);
        return PanelActionResult.Done();
    }
}
