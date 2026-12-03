using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure;

/// <summary>
/// The SolusVM 2 API (<c>/api/v1</c>) as <see cref="ISolusApi"/>: the paths, bodies and answers of the calls the plugin
/// makes, the reading of every page of a listing, and the bounded waits for a change to show.
/// </summary>
internal sealed class SolusApiClient : ISolusApi
{
    /// <summary>
    /// Sends the calls and classifies their answers.
    /// </summary>
    private readonly SolusSender _sender;

    /// <summary>
    /// Waits for a server to show a change.
    /// </summary>
    private readonly SolusWaiter _waiter;

    /// <summary>
    /// How many pages one listing reads at most.
    /// </summary>
    private readonly int _maxPages;

    /// <summary>
    /// Initializes the client.
    /// </summary>
    /// <param name="http">The client created by the host's transport for this operation.</param>
    /// <param name="endpoint">Where the panel answers and the token to sign with.</param>
    /// <param name="time">The clock the deadlines and waits are measured on.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read, for how long, and how many pages.</param>
    public SolusApiClient(HttpClient http, SolusEndpoint endpoint, TimeProvider time, ILogger logger, SolusLimits limits)
    {
        _sender = new SolusSender(http, endpoint, logger, limits, time);
        _waiter = new SolusWaiter(time);
        _maxPages = limits.MaxPages;
    }

    /// <inheritdoc/>
    public async Task<SolusResult<SolusServer>> GetServerAsync(int id, CancellationToken ct)
    {
        var answer = await _sender.SendAsync<SolusServerEnvelopeWire>(
            SolusCall.Get(SolusOperations.GetServer, SolusPaths.Server(id), []),
            ct);
        return answer.Failure is { } failure
            ? SolusResult<SolusServer>.Fail(failure)
            : SolusResult<SolusServer>.Accept(Required(SolusWireMapper.ToServer(answer.Value.Data), SolusOperations.GetServer));
    }

    /// <inheritdoc/>
    public async Task<SolusResult<IReadOnlyList<SolusServer>>> FindServersByNameAsync(string name, CancellationToken ct)
    {
        var all = await ReadAllAsync<SolusServersWire, SolusServer>(
            SolusOperations.FindServers,
            SolusPaths.Servers,
            [new(SolusQuery.Search, name)],
            SolusWireMapper.ToServerPage,
            ct);

        // The search matching is not documented, so only servers whose name is exactly the one asked for are kept.
        return all.Failure is { } failure
            ? SolusResult<IReadOnlyList<SolusServer>>.Fail(failure)
            : SolusResult<IReadOnlyList<SolusServer>>.Accept(
                all.Value.Where(server => string.Equals(server.Name, name, StringComparison.Ordinal)).ToList());
    }

    /// <inheritdoc/>
    public async Task<SolusResult<SolusPage<SolusServer>>> ListServersAsync(int page, CancellationToken ct)
    {
        var answer = await _sender.SendAsync<SolusServersWire>(
            SolusCall.Get(SolusOperations.ListServers, SolusPaths.Servers, [PageArgument(page)]),
            ct);
        return answer.Failure is { } failure
            ? SolusResult<SolusPage<SolusServer>>.Fail(failure)
            : SolusResult<SolusPage<SolusServer>>.Accept(SolusWireMapper.ToServerPage(answer.Value, page));
    }

    /// <inheritdoc/>
    public async Task<SolusResult<IReadOnlyList<VirtualServerPlan>>> ListPlansAsync(CancellationToken ct)
    {
        var plans = await ReadAllAsync<SolusPlansWire, VirtualServerPlan>(
            SolusOperations.ListPlans,
            SolusPaths.Plans,
            [],
            SolusWireMapper.ToPlanPage,
            ct);
        return plans.Failure is { } failure
            ? SolusResult<IReadOnlyList<VirtualServerPlan>>.Fail(failure)
            : SolusResult<IReadOnlyList<VirtualServerPlan>>.Accept(plans.Value.DistinctBy(plan => plan.Name).ToList());
    }

    /// <inheritdoc/>
    public async Task<SolusResult<IReadOnlyList<VirtualServerImage>>> ListImagesAsync(CancellationToken ct)
    {
        var images = await ReadAllAsync<SolusOsImagesWire, VirtualServerImage>(
            SolusOperations.ListImages,
            SolusPaths.OsImages,
            [],
            SolusWireMapper.ToImagePage,
            ct);
        return images.Failure is { } failure
            ? SolusResult<IReadOnlyList<VirtualServerImage>>.Fail(failure)
            : SolusResult<IReadOnlyList<VirtualServerImage>>.Accept(images.Value.DistinctBy(image => image.Id).ToList());
    }

    /// <inheritdoc/>
    public async Task<SolusResult<IReadOnlyList<VirtualServerLocation>>> ListLocationsAsync(CancellationToken ct)
    {
        var locations = await ReadAllAsync<SolusLocationsWire, VirtualServerLocation>(
            SolusOperations.ListLocations,
            SolusPaths.Locations,
            [],
            SolusWireMapper.ToLocationPage,
            ct);
        return locations.Failure is { } failure
            ? SolusResult<IReadOnlyList<VirtualServerLocation>>.Fail(failure)
            : SolusResult<IReadOnlyList<VirtualServerLocation>>.Accept(
                locations.Value.DistinctBy(location => location.Id).ToList());
    }

    /// <inheritdoc/>
    public async Task<SolusResult<SolusServer>> CreateServerAsync(SolusNewServer server, CancellationToken ct)
    {
        var body = new SolusCreateServerWire(
            server.Name,
            SolusServiceMarker.For(server.ServiceId),
            server.Password,
            server.PlanId,
            server.LocationId,
            server.OsVersionId,
            server.UserData);
        var answer = await _sender.SendAsync<SolusServerEnvelopeWire>(
            SolusCall.Post(SolusOperations.CreateServer, SolusPaths.Servers, body),
            ct);
        return answer.Failure is { } failure
            ? SolusResult<SolusServer>.Fail(failure)
            : SolusResult<SolusServer>.Accept(Required(SolusWireMapper.ToServer(answer.Value.Data), SolusOperations.CreateServer));
    }

    /// <inheritdoc/>
    public async Task<SolusResult> StartAsync(int id, CancellationToken ct)
    {
        var sent = await _sender.SendAsync(SolusCall.Post(SolusOperations.Start, SolusPaths.ServerAction(id, SolusPaths.Start)), ct);
        return await SettleAsync(sent, id, server => server?.Status == SolusServerStatus.Started && !server.IsProcessing, ct);
    }

    /// <inheritdoc/>
    public async Task<SolusResult> StopAsync(int id, bool force, CancellationToken ct)
    {
        var sent = await _sender.SendAsync(
            SolusCall.Post(SolusOperations.Stop, SolusPaths.ServerAction(id, SolusPaths.Stop), new SolusStopWire(force)),
            ct);
        return await SettleAsync(sent, id, server => server?.Status == SolusServerStatus.Stopped && !server.IsProcessing, ct);
    }

    /// <inheritdoc/>
    public Task<SolusResult> RestartAsync(int id, CancellationToken ct)
    {
        return _sender.SendAsync(
            SolusCall.Post(SolusOperations.Restart, SolusPaths.ServerAction(id, SolusPaths.Restart), new SolusStopWire(false)),
            ct);
    }

    /// <inheritdoc/>
    public async Task<SolusResult> DeleteServerAsync(int id, CancellationToken ct)
    {
        var sent = await _sender.SendAsync(SolusCall.Delete(SolusOperations.DeleteServer, SolusPaths.Server(id)), ct);
        return await SettleAsync(sent, id, server => server is null, ct);
    }

    /// <inheritdoc/>
    public async Task<SolusResult> ResizeAsync(int id, int planId, CancellationToken ct)
    {
        var sent = await _sender.SendAsync(
            SolusCall.Post(SolusOperations.Resize, SolusPaths.ServerAction(id, SolusPaths.Resize), new SolusResizeWire(planId, true)),
            ct);
        return await SettleAsync(sent, id, server => server is { IsSettled: true } && server.PlanId == planId, ct);
    }

    /// <inheritdoc/>
    public async Task<SolusResult> ReinstallAsync(int id, int osVersionId, string? userData, CancellationToken ct)
    {
        var sent = await _sender.SendAsync(
            SolusCall.Post(
                SolusOperations.Reinstall,
                SolusPaths.ServerAction(id, SolusPaths.Reinstall),
                new SolusReinstallWire(osVersionId, userData)),
            ct);
        if (sent.Failure is not null)
        {
            return sent;
        }

        // The reinstall runs as a task; the panel shows it as processing and the server as settled again at its end.
        var ended = await _waiter.UntilAsync(
            token => GetServerAsync(id, token),
            server => server is { IsSettled: true },
            SolusPolling.ReinstallWait,
            ct);
        return ended
            ? SolusResult.Accept()
            : throw new SolusApiException(SolusApiFailureKind.Unsettled, SolusOperations.Reinstall, "the reinstall did not end in time");
    }

    /// <inheritdoc/>
    public async Task<SolusResult<VirtualServerRootPassword>> ResetPasswordAsync(int id, CancellationToken ct)
    {
        var answer = await _sender.SendAsync<SolusPasswordEnvelopeWire>(
            SolusCall.Post(
                SolusOperations.ResetPassword,
                SolusPaths.ServerAction(id, SolusPaths.ResetPassword),
                new SolusResetPasswordWire(false)),
            ct);
        if (answer.Failure is { } failure)
        {
            return SolusResult<VirtualServerRootPassword>.Fail(failure);
        }

        return answer.Value.Data?.Password is { Length: > 0 } password
            ? SolusResult<VirtualServerRootPassword>.Accept(new VirtualServerRootPassword(password))
            : throw new SolusApiException(SolusApiFailureKind.Unexpected, SolusOperations.ResetPassword, "the answer holds no password");
    }

    /// <summary>
    /// Builds the page argument of a listing.
    /// </summary>
    /// <param name="page">The page number.</param>
    /// <returns>The argument.</returns>
    private static KeyValuePair<string, string> PageArgument(int page)
    {
        return new KeyValuePair<string, string>(SolusQuery.Page, SolusIds.Format(page));
    }

    /// <summary>
    /// Takes a mapped resource the answer must have held.
    /// </summary>
    /// <param name="server">The mapped server, or <see langword="null"/> when the answer held none the plugin can use.</param>
    /// <param name="operation">The label of the call.</param>
    /// <returns>The server.</returns>
    /// <exception cref="SolusApiException">The answer held no usable server.</exception>
    private static SolusServer Required(SolusServer? server, string operation)
    {
        return server ?? throw new SolusApiException(SolusApiFailureKind.Unexpected, operation, "the answer holds no server");
    }

    /// <summary>
    /// Waits, after a call the panel accepted, until the server shows the change.
    /// </summary>
    /// <param name="sent">The result of the call.</param>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="reached">The state that shows the change; <see langword="null"/> means the server is gone.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The refusal of the call, success, or <c>Unfinished</c> when the change did not show in time.</returns>
    private async Task<SolusResult> SettleAsync(
        SolusResult sent,
        int id,
        Func<SolusServer?, bool> reached,
        CancellationToken ct)
    {
        if (sent.Failure is not null)
        {
            return sent;
        }

        var shown = await _waiter.UntilAsync(token => GetServerAsync(id, token), reached, SolusPolling.ChangeWait, ct);
        return shown ? SolusResult.Accept() : SolusResult.Fail(SolusFailure.Unfinished);
    }

    /// <summary>
    /// Reads every page of a listing, up to the page limit.
    /// </summary>
    /// <typeparam name="TWire">The shape of one page.</typeparam>
    /// <typeparam name="TItem">The mapped item.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path of the collection.</param>
    /// <param name="query">The query arguments other than the page.</param>
    /// <param name="map">Maps one page.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every item of every page, or the refusal of a page.</returns>
    /// <exception cref="SolusApiException">The listing has more pages than the plugin reads, or a page was thrown.</exception>
    private async Task<SolusResult<IReadOnlyList<TItem>>> ReadAllAsync<TWire, TItem>(
        string operation,
        string path,
        IReadOnlyList<KeyValuePair<string, string>> query,
        Func<TWire, int, SolusPage<TItem>> map,
        CancellationToken ct)
        where TWire : class
    {
        var items = new List<TItem>();
        int? page = 1;
        for (var read = 0; page is { } current; read++)
        {
            if (read >= _maxPages)
            {
                throw new SolusApiException(SolusApiFailureKind.Unexpected, operation, "the listing has more pages than the plugin reads");
            }

            var answer = await _sender.SendAsync<TWire>(SolusCall.Get(operation, path, [.. query, PageArgument(current)]), ct);
            if (answer.Failure is { } failure)
            {
                return SolusResult<IReadOnlyList<TItem>>.Fail(failure);
            }

            var mapped = map(answer.Value, current);
            items.AddRange(mapped.Items);
            page = mapped.NextPage;
        }

        return SolusResult<IReadOnlyList<TItem>>.Accept(items);
    }
}
