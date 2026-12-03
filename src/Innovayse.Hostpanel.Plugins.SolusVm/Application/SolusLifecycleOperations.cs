using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Application;

/// <summary>
/// Create, terminate, rebuild, change plan and reset the root password. A create is keyed on the host name and on the
/// service marker the create writes into the description in the same request: a server with the name and the marker of
/// the same service is the earlier attempt (<c>AlreadyApplied</c>), a server with the name and no such marker makes the
/// name unusable (<c>NameInvalid</c>). A terminate really deletes the server, and a server is treated as gone only when
/// the panel answers that it does not exist.
/// </summary>
internal sealed class SolusLifecycleOperations
{
    /// <summary>
    /// Structured logger; it receives only service ids.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// The marks of the servers: a rebuild is refused for a suspended one, a reinstall that was sent is remembered so it
    /// is never sent twice, and a deleted server loses its marks.
    /// </summary>
    private readonly ISolusMarks _marks;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    /// <param name="marks">The marks of the servers.</param>
    public SolusLifecycleOperations(ILogger logger, ISolusMarks marks)
    {
        _logger = logger;
        _marks = marks;
    }

    /// <summary>
    /// Creates a server, or finds the one an earlier attempt created.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="context">The create.</param>
    /// <param name="location">The location id the host chose or the settings name, or <see langword="null"/>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The server, or a refusal. The panel sets the root password the host chose, so no generated password is answered,
    /// and a repeated create answers <c>AlreadyApplied</c> with the same reference. A request the panel refuses as
    /// invalid (HTTP 422, which includes a quota or capacity refusal) is <c>Other</c>.
    /// </returns>
    /// <exception cref="SolusApiException">The panel answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> CreateAsync(
        ISolusApi api,
        VirtualServerCreateContext context,
        string? location,
        CancellationToken ct)
    {
        if (!SolusNames.IsValid(context.Name))
        {
            return Refused(PanelRefusalReason.NameInvalid);
        }

        if (!SolusIds.TryParse(context.Plan.Name, out var planId))
        {
            return Refused(PanelRefusalReason.PackageUnknown);
        }

        if (!SolusIds.TryParse(context.ImageId, out var osVersionId))
        {
            return Refused(PanelRefusalReason.ImageUnknown);
        }

        if (string.IsNullOrEmpty(context.RootPassword))
        {
            return Refused(PanelRefusalReason.PasswordRejected);
        }

        if (!SolusIds.TryParse(location, out var locationId))
        {
            return Refused(PanelRefusalReason.Other);
        }

        if (context.SshPublicKey is { } key && !SolusUserData.IsValidKey(key))
        {
            return Refused(PanelRefusalReason.Other);
        }

        var existing = await api.FindServersByNameAsync(context.Name, ct);
        if (existing.Failure is { } lookup)
        {
            return Refused(SolusErrors.ToRefusal(lookup));
        }

        if (existing.Value.Count > 0)
        {
            return EarlierAttempt(existing.Value, context.Service.ServiceId);
        }

        var plans = await api.ListPlansAsync(ct);
        if (plans.Failure is { } planFailure)
        {
            return Refused(SolusErrors.ToRefusal(planFailure));
        }

        if (!plans.Value.Any(plan => plan.Name == context.Plan.Name))
        {
            return Refused(PanelRefusalReason.PackageUnknown);
        }

        var images = await api.ListImagesAsync(ct);
        if (images.Failure is { } imageFailure)
        {
            return Refused(SolusErrors.ToRefusal(imageFailure));
        }

        if (!images.Value.Any(image => image.Id == context.ImageId))
        {
            return Refused(PanelRefusalReason.ImageUnknown);
        }

        var created = await api.CreateServerAsync(
            new SolusNewServer(
                context.Name,
                planId,
                locationId,
                osVersionId,
                context.RootPassword,
                context.Service.ServiceId,
                SolusUserData.For(context.SshPublicKey)),
            ct);
        if (created.Failure is { } failure)
        {
            return Refused(SolusErrors.ToRefusal(failure));
        }

        _logger.LogInformation("SolusVM server created for service {ServiceId}.", context.Service.ServiceId);
        var server = created.Value;
        return ValueResult<VirtualServerInstance, PanelRefusalReason>.Done(
            new VirtualServerInstance(server.Reference, server.Ipv4Address, server.Ipv6Address, null));
    }

    /// <summary>
    /// Deletes a server for good.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c> when the server was deleted now, <c>AlreadyApplied</c> when the panel holds no such server (or
    /// the host never got a reference), <c>Pending</c> when the panel accepted the delete and still holds the server
    /// after the wait, <c>Refused</c> when the panel refused and the server is still there.
    /// </returns>
    /// <exception cref="SolusApiException">The outcome is unknown, or the server is processing a task.</exception>
    public async Task<PanelActionResult> TerminateAsync(ISolusApi api, PanelService service, CancellationToken ct)
    {
        if (!SolusIds.TryParse(service.ProvisioningRef, out var id))
        {
            return PanelActionResult.AlreadyDone();
        }

        var loaded = await api.GetServerAsync(id, ct);
        if (loaded.Failure == SolusFailure.NotFound)
        {
            await _marks.ClearAsync(id, ct);
            return PanelActionResult.AlreadyDone();
        }

        if (loaded.Failure is { } readFailure)
        {
            return SolusServerAccess.ActionFor(readFailure);
        }

        if (loaded.Value.IsProcessing)
        {
            // A delete that an earlier call sent may be running; a second one is not sent while a task runs.
            return PanelActionResult.Pending();
        }

        var deleted = await api.DeleteServerAsync(id, ct);
        if (deleted.Failure == SolusFailure.NotFound)
        {
            await _marks.ClearAsync(id, ct);
            return PanelActionResult.AlreadyDone();
        }

        if (deleted.Failure is { } failure)
        {
            return SolusServerAccess.ActionFor(failure);
        }

        await _marks.ClearAsync(id, ct);
        _logger.LogInformation("SolusVM server of service {ServiceId} deleted.", service.ServiceId);
        return PanelActionResult.Done();
    }

    /// <summary>
    /// Reinstalls a server from an OS image version, erasing its disk, then resets the root password. The reinstall call
    /// takes no password, so the password the host asked for cannot be applied; the panel generates one on the reset and
    /// it is answered. The <see cref="SolusMark.Reinstalling"/> mark is set before the reinstall is sent and kept until the
    /// password has been reset, so a repeat after an unknown outcome never erases the disk again: it only waits for the
    /// server to settle and resets the password.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="context">The server and the image.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The root password the panel generated, <c>NotFound</c>, or a refusal.</returns>
    /// <exception cref="SolusApiException">
    /// The outcome is unknown, the server is processing a task, or the reinstall did not end within the wait.
    /// </exception>
    public async Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> RebuildAsync(
        ISolusApi api,
        VirtualServerRebuildContext context,
        CancellationToken ct)
    {
        var loaded = await SolusServerAccess.LoadAsync(api, context.Service, ct);
        if (loaded.Failure is { } missing)
        {
            return SolusServerAccess.ValueFor<VirtualServerRootPassword>(missing);
        }

        var server = loaded.Value;
        if (await _marks.IsSetAsync(server.Id, SolusMark.Suspended, ct))
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
        }

        if (await _marks.IsSetAsync(server.Id, SolusMark.Reinstalling, ct))
        {
            SolusServerAccess.RequireSettled(server);
            _logger.LogWarning(
                "SolusVM reinstall of service {ServiceId} was sent earlier and is not sent again.",
                context.Service.ServiceId);
            return await ResetAfterReinstallAsync(api, server.Id, context.Service.ServiceId, ct);
        }

        if (!SolusIds.TryParse(context.ImageId, out var osVersionId))
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(PanelRefusalReason.ImageUnknown);
        }

        if (context.SshPublicKey is { } key && !SolusUserData.IsValidKey(key))
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(PanelRefusalReason.Other);
        }

        SolusServerAccess.RequireSettled(server);
        var images = await api.ListImagesAsync(ct);
        if (images.Failure is { } imageFailure)
        {
            return SolusServerAccess.ValueFor<VirtualServerRootPassword>(imageFailure);
        }

        if (!images.Value.Any(image => image.Id == context.ImageId))
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(PanelRefusalReason.ImageUnknown);
        }

        await _marks.SetAsync(server.Id, SolusMark.Reinstalling, true, ct);
        var reinstalled = await api.ReinstallAsync(server.Id, osVersionId, SolusUserData.For(context.SshPublicKey), ct);
        if (reinstalled.Failure is { } failure)
        {
            // The panel refused the reinstall, so the disk was not touched and the mark must not hold a later one back.
            await _marks.SetAsync(server.Id, SolusMark.Reinstalling, false, ct);
            return SolusServerAccess.ValueFor<VirtualServerRootPassword>(failure);
        }

        _logger.LogInformation("SolusVM server of service {ServiceId} reinstalled.", context.Service.ServiceId);
        return await ResetAfterReinstallAsync(api, server.Id, context.Service.ServiceId, ct);
    }

    /// <summary>
    /// Moves a server to another plan, keeping its disk.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="context">The server and the plan.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>AlreadyApplied</c> for a server already on the plan, <c>PackageUnknown</c> for a plan the panel does not list,
    /// <c>Pending</c> while the panel has not settled the server on the plan, otherwise the outcome of the resize.
    /// </returns>
    /// <exception cref="SolusApiException">The outcome is unknown, or the server is processing another task.</exception>
    public async Task<PanelActionResult> ChangePlanAsync(
        ISolusApi api,
        PanelChangePackageContext context,
        CancellationToken ct)
    {
        var loaded = await SolusServerAccess.LoadAsync(api, context.Service, ct);
        if (loaded.Failure is { } missing)
        {
            return SolusServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (await _marks.IsSetAsync(server.Id, SolusMark.Suspended, ct))
        {
            return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
        }

        if (!SolusIds.TryParse(context.Package.Name, out var planId))
        {
            return PanelActionResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        if (server.PlanId == planId)
        {
            return server.IsSettled ? PanelActionResult.AlreadyDone() : PanelActionResult.Pending();
        }

        var plans = await api.ListPlansAsync(ct);
        if (plans.Failure is { } planFailure)
        {
            return SolusServerAccess.ActionFor(planFailure);
        }

        if (!plans.Value.Any(plan => plan.Name == context.Package.Name))
        {
            return PanelActionResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        SolusServerAccess.RequireSettled(server);
        var resized = await api.ResizeAsync(server.Id, planId, ct);
        if (resized.Failure is null)
        {
            _logger.LogInformation("SolusVM server of service {ServiceId} moved to another plan.", context.Service.ServiceId);
        }

        return SolusServerAccess.ActionFor(resized, PanelActionResult.Done());
    }

    /// <summary>
    /// Resets the root password. The panel generates the new password and answers it; the password the host asked for
    /// cannot be set through the API.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="context">The server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The generated password, <c>NotFound</c>, <c>AccessDenied</c> for a suspended server, or a refusal.</returns>
    /// <exception cref="SolusApiException">The outcome is unknown, or the server is processing a task.</exception>
    public async Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> ResetRootPasswordAsync(
        ISolusApi api,
        PanelChangePasswordContext context,
        CancellationToken ct)
    {
        var loaded = await SolusServerAccess.LoadAsync(api, context.Service, ct);
        if (loaded.Failure is { } missing)
        {
            return SolusServerAccess.ValueFor<VirtualServerRootPassword>(missing);
        }

        if (await _marks.IsSetAsync(loaded.Value.Id, SolusMark.Suspended, ct))
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
        }

        SolusServerAccess.RequireSettled(loaded.Value);
        var reset = await api.ResetPasswordAsync(loaded.Value.Id, ct);
        if (reset.Failure is { } failure)
        {
            return SolusServerAccess.ValueFor<VirtualServerRootPassword>(failure);
        }

        _logger.LogInformation("SolusVM root password of service {ServiceId} reset.", context.Service.ServiceId);
        return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Done(reset.Value);
    }

    /// <summary>
    /// Resets the password of a server whose reinstall has ended, then clears the reinstalling mark.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="serviceId">The host's id of the service, for the log.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The generated password, or a refusal.</returns>
    private async Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> ResetAfterReinstallAsync(
        ISolusApi api,
        int id,
        int serviceId,
        CancellationToken ct)
    {
        var reset = await api.ResetPasswordAsync(id, ct);
        if (reset.Failure is { } failure)
        {
            return SolusServerAccess.ValueFor<VirtualServerRootPassword>(failure);
        }

        await _marks.SetAsync(id, SolusMark.Reinstalling, false, ct);
        _logger.LogInformation("SolusVM root password of service {ServiceId} reset after the reinstall.", serviceId);
        return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Done(reset.Value);
    }

    /// <summary>
    /// Builds a refused create.
    /// </summary>
    /// <param name="reason">Why.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<VirtualServerInstance, PanelRefusalReason> Refused(PanelRefusalReason reason)
    {
        return ValueResult<VirtualServerInstance, PanelRefusalReason>.Refused(reason);
    }

    /// <summary>
    /// Answers a create that found servers under its name: the earlier attempt of the same service, or a stranger's.
    /// </summary>
    /// <param name="holders">The servers with the name; at least one.</param>
    /// <param name="serviceId">The host's id of the service that asks.</param>
    /// <returns>
    /// <c>AlreadyApplied</c> with the reference of the server that carries the marker of the service, otherwise
    /// <c>NameInvalid</c>. The panel applied the password the host sent, so none is lost and none is answered.
    /// </returns>
    private static ValueResult<VirtualServerInstance, PanelRefusalReason> EarlierAttempt(
        IReadOnlyList<SolusServer> holders,
        int serviceId)
    {
        var earlier = holders.FirstOrDefault(holder => SolusServiceMarker.IsOwnedBy(holder.Description, serviceId));
        return earlier is null
            ? Refused(PanelRefusalReason.NameInvalid)
            : ValueResult<VirtualServerInstance, PanelRefusalReason>.AlreadyDone(
                new VirtualServerInstance(earlier.Reference, earlier.Ipv4Address, earlier.Ipv6Address, null));
    }
}
