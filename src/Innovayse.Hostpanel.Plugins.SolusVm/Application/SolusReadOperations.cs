using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Application;

/// <summary>
/// The reads: usage, console, the plan, image and location catalogues, the server listing and the connection test.
/// None of them changes a server.
/// </summary>
internal sealed class SolusReadOperations
{
    /// <summary>
    /// The clock the usage figures are stamped with.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// The marks of the servers, which say whether one is suspended.
    /// </summary>
    private readonly ISolusMarks _marks;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="time">The clock the usage figures are stamped with.</param>
    /// <param name="marks">The marks of the servers.</param>
    public SolusReadOperations(TimeProvider time, ISolusMarks marks)
    {
        _time = time;
        _marks = marks;
    }

    /// <summary>
    /// Reads the figures the server resource carries: the power state, the processor load, the memory and disk of the
    /// server, the actual disk size and the traffic the panel counts. The panel reports no memory in use and the plan's
    /// traffic quota is not expressed in a unit the documentation names, so those figures are absent.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The figures, or <c>NotFound</c>.</returns>
    /// <exception cref="SolusApiException">The panel answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerUsage, PanelRefusalReason>> UsageAsync(
        ISolusApi api,
        PanelService service,
        CancellationToken ct)
    {
        var loaded = await SolusServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return SolusServerAccess.ValueFor<VirtualServerUsage>(missing);
        }

        var server = loaded.Value;
        var suspended = await _marks.IsSetAsync(server.Id, SolusMark.Suspended, ct);
        return ValueResult<VirtualServerUsage, PanelRefusalReason>.Done(
            new VirtualServerUsage(
                server.PowerStateWhen(suspended),
                server.CpuPercent,
                null,
                server.MemoryBytes,
                server.DiskUsedBytes,
                server.DiskBytes,
                server.TrafficBytes,
                null,
                _time.GetUtcNow()));
    }

    /// <summary>
    /// Answers a console request. The panel's <c>vnc_up</c> call answers a proxy host and port, not an address that
    /// carries its own time limited credential, so there is nothing the host could hand a client safely: a server the
    /// panel holds is answered <c>NotSupported</c>.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>NotFound</c> for a server the panel does not hold, otherwise <c>NotSupported</c>.</returns>
    /// <exception cref="SolusApiException">The panel answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerConsole, PanelRefusalReason>> ConsoleAsync(
        ISolusApi api,
        PanelService service,
        CancellationToken ct)
    {
        var loaded = await SolusServerAccess.LoadAsync(api, service, ct);
        return loaded.Failure is { } missing
            ? SolusServerAccess.ValueFor<VirtualServerConsole>(missing)
            : ValueResult<VirtualServerConsole, PanelRefusalReason>.NotSupported();
    }

    /// <summary>
    /// Lists the OS image versions.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every image once, or a refusal.</returns>
    /// <exception cref="SolusApiException">The panel answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>> ListImagesAsync(
        ISolusApi api,
        CancellationToken ct)
    {
        var images = await api.ListImagesAsync(ct);
        return images.Failure is { } failure
            ? ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>.Refused(SolusErrors.ToRefusal(failure))
            : ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>.Done(images.Value);
    }

    /// <summary>
    /// Lists the plans.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every plan once, or a refusal.</returns>
    /// <exception cref="SolusApiException">The panel answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>> ListPlansAsync(
        ISolusApi api,
        CancellationToken ct)
    {
        var plans = await api.ListPlansAsync(ct);
        return plans.Failure is { } failure
            ? ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>.Refused(SolusErrors.ToRefusal(failure))
            : ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>.Done(plans.Value);
    }

    /// <summary>
    /// Lists the locations, each with the plans it offers.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every location once, or a refusal.</returns>
    /// <exception cref="SolusApiException">The panel answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>> ListLocationsAsync(
        ISolusApi api,
        CancellationToken ct)
    {
        var locations = await api.ListLocationsAsync(ct);
        return locations.Failure is { } failure
            ? ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>.Refused(SolusErrors.ToRefusal(failure))
            : ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>.Done(locations.Value);
    }

    /// <summary>
    /// Lists one page of the servers. The cursor is the number of the page, as the previous page handed it out.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="cursor">The cursor of the previous page, or <see langword="null"/> for the first page.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page, or <c>Other</c> for a cursor this plugin cannot have handed out.</returns>
    /// <exception cref="SolusApiException">The panel answered something that leaves the outcome unknown.</exception>
    public async Task<PanelAccountListResult> ListServersAsync(ISolusApi api, string? cursor, CancellationToken ct)
    {
        var page = 1;
        if (cursor is not null && !SolusIds.TryParse(cursor, out page))
        {
            return PanelAccountListResult.Refused(PanelRefusalReason.Other);
        }

        var listed = await api.ListServersAsync(page, ct);
        if (listed.Failure is { } failure)
        {
            return PanelAccountListResult.Refused(SolusErrors.ToRefusal(failure));
        }

        var accounts = new List<PanelAccount>();
        foreach (var server in listed.Value.Items)
        {
            var suspended = await _marks.IsSetAsync(server.Id, SolusMark.Suspended, ct);
            accounts.Add(new PanelAccount(
                server.Reference,
                server.Name,
                suspended ? PanelAccountStatus.Suspended : PanelAccountStatus.Active,
                server.PlanId is { } plan ? SolusIds.Format(plan) : null,
                null));
        }

        var next = listed.Value.NextPage is { } number ? SolusIds.Format(number) : null;
        return PanelAccountListResult.Page(accounts, next);
    }

    /// <summary>
    /// Checks that the token is accepted by reading the first page of servers. It never throws for a panel that cannot
    /// be reached: that is the answer it exists to give. The API documents no version call and its <c>meta.total</c> is
    /// documented as a number of pages, so neither a version nor a server count is answered.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Connected</c>, <c>AuthenticationFailed</c> when the token is refused, <c>Unreachable</c> otherwise.</returns>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(ISolusApi api, CancellationToken ct)
    {
        try
        {
            var listed = await api.ListServersAsync(1, ct);
            return listed.Failure switch
            {
                null => PanelConnectionTestResult.Connected(null, null),
                SolusFailure.AccessDenied => PanelConnectionTestResult.Failed(PanelConnectionOutcome.AuthenticationFailed),
                _ => PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable),
            };
        }
        catch (SolusApiException)
        {
            // Every transport fault, deadline and unusable answer is a SolusApiException: it is the answer asked for.
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }
}
