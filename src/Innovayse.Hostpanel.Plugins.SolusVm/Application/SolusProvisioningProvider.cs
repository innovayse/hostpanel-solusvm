using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.Store;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure;
using Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Application;

/// <summary>
/// SolusVM 2 as a Hostpanel virtual server plugin (<see cref="IVirtualServerPlugin"/>, with the server listing of
/// <see cref="IVirtualServerListPlugin"/> and the location catalogue of <see cref="IVirtualServerLocationPlugin"/> and the hard power off of <see cref="IVirtualServerPowerOffPlugin"/>). One
/// instance serves every panel: each call carries its server record, whose host name and port are the operator's panel
/// and whose API token is a SolusVM 2 API token, and the plugin keeps no state between calls. The provisioning reference
/// of a virtual server is its SolusVM id. A create is keyed on the host name the host chose and on a service marker
/// written into the description in the same request, so a repeated create finds the server and answers
/// <see cref="PanelOperationOutcome.AlreadyApplied"/>.
/// </summary>
/// <remarks>
/// A power change, a plan change or a delete waits for the panel to show it, for ninety seconds on the clock, and is
/// answered <see cref="PanelOperationOutcome.Pending"/> when it has not by then. A reinstall waits three minutes and is
/// thrown when it has not ended, keeping a mark so it is never sent twice. An answer that is not a clear, final refusal
/// (a rate limit, a server error, a panel that cannot be reached, any client error other than 401, 403, 404 and 422) is
/// thrown, so the host retries and a create that never reached the panel leaves the service pending. The panel's own
/// sentences are never read, returned or logged. The console is not offered, because the API answers no address a
/// client could open safely.
/// </remarks>
public sealed class SolusProvisioningProvider
    : ProvisioningProviderBase, IVirtualServerListPlugin, IVirtualServerLocationPlugin, IVirtualServerPowerOffPlugin
{
    /// <summary>
    /// The plugin id as declared in plugin.json.
    /// </summary>
    public const string PluginId = "solusvm";

    /// <summary>
    /// The host's transport, the only way the plugin reaches the panel.
    /// </summary>
    private readonly IPanelTransport _transport;

    /// <summary>
    /// The clock the waits and the usage figures are measured on.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// Start, stop, restart, suspend and unsuspend.
    /// </summary>
    private readonly SolusPowerOperations _power;

    /// <summary>
    /// Create, terminate, rebuild, change plan and password reset.
    /// </summary>
    private readonly SolusLifecycleOperations _lifecycle;

    /// <summary>
    /// Usage, console, catalogues, listing and connection test.
    /// </summary>
    private readonly SolusReadOperations _reads;

    /// <summary>
    /// Initializes the provider; called by the plugin activator through its one public constructor.
    /// </summary>
    /// <param name="configuration">The configuration the host composed for this plugin; it holds no server data.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport, which creates the client every request is sent on.</param>
    /// <param name="store">The host's plugin-wide store, where the marks of the servers are kept.</param>
    public SolusProvisioningProvider(
        IConfiguration configuration,
        ILogger<SolusProvisioningProvider> logger,
        IPanelTransport transport,
        IPluginStore store)
        : this(configuration, logger, transport, store, TimeProvider.System)
    {
    }

    /// <summary>
    /// Test seam: initializes the provider with a clock the test controls. Internal, so the activator never sees it.
    /// </summary>
    /// <param name="configuration">The configuration the host composed for this plugin.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport.</param>
    /// <param name="store">The host's plugin-wide store.</param>
    /// <param name="time">The clock the waits and the usage figures are measured on.</param>
    internal SolusProvisioningProvider(
        IConfiguration configuration,
        ILogger<SolusProvisioningProvider> logger,
        IPanelTransport transport,
        IPluginStore store,
        TimeProvider time)
        : base(PluginId, configuration, logger)
    {
        _transport = transport;
        _time = time;
        var marks = new SolusMarkStore(store);
        _power = new SolusPowerOperations(logger, marks);
        _lifecycle = new SolusLifecycleOperations(logger, marks);
        _reads = new SolusReadOperations(time, marks);
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> CreateServerAsync(
        VirtualServerCreateContext context,
        CancellationToken ct)
    {
        return OnPanelAsync(
            context.Server,
            Denied<VirtualServerInstance>(),
            api => _lifecycle.CreateAsync(api, context, context.LocationId?.Trim() ?? ConfiguredLocation(), ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> StartServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnPanelAsync(context.Server, DeniedAction(), api => _power.StartAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> StopServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnPanelAsync(context.Server, DeniedAction(), api => _power.StopAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> PowerOffServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnPanelAsync(context.Server, DeniedAction(), api => _power.PowerOffAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> RebootServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnPanelAsync(context.Server, DeniedAction(), api => _power.RebootAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> SuspendServerAsync(PanelSuspendContext context, CancellationToken ct)
    {
        return OnPanelAsync(context.Server, DeniedAction(), api => _power.SuspendAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> UnsuspendServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnPanelAsync(context.Server, DeniedAction(), api => _power.UnsuspendAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> TerminateServerAsync(PanelTerminateContext context, CancellationToken ct)
    {
        return OnPanelAsync(context.Server, DeniedAction(), api => _lifecycle.TerminateAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> RebuildServerAsync(
        VirtualServerRebuildContext context,
        CancellationToken ct)
    {
        return OnPanelAsync(
            context.Server,
            Denied<VirtualServerRootPassword>(),
            api => _lifecycle.RebuildAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> ChangePlanAsync(PanelChangePackageContext context, CancellationToken ct)
    {
        return OnPanelAsync(context.Server, DeniedAction(), api => _lifecycle.ChangePlanAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> ResetRootPasswordAsync(
        PanelChangePasswordContext context,
        CancellationToken ct)
    {
        return OnPanelAsync(
            context.Server,
            Denied<VirtualServerRootPassword>(),
            api => _lifecycle.ResetRootPasswordAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerConsole, PanelRefusalReason>> CreateConsoleSessionAsync(
        PanelAccountContext context,
        CancellationToken ct)
    {
        return OnPanelAsync(
            context.Server,
            Denied<VirtualServerConsole>(),
            api => _reads.ConsoleAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerUsage, PanelRefusalReason>> GetServerUsageAsync(
        PanelAccountContext context,
        CancellationToken ct)
    {
        return OnPanelAsync(
            context.Server,
            Denied<VirtualServerUsage>(),
            api => _reads.UsageAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>> ListImagesAsync(
        VirtualServerCatalogContext context,
        CancellationToken ct)
    {
        return OnPanelAsync(
            context.Server,
            Denied<IReadOnlyList<VirtualServerImage>>(),
            api => _reads.ListImagesAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>> ListPlansAsync(
        VirtualServerCatalogContext context,
        CancellationToken ct)
    {
        return OnPanelAsync(
            context.Server,
            Denied<IReadOnlyList<VirtualServerPlan>>(),
            api => _reads.ListPlansAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>> ListLocationsAsync(
        VirtualServerCatalogContext context,
        CancellationToken ct)
    {
        return OnPanelAsync(
            context.Server,
            Denied<IReadOnlyList<VirtualServerLocation>>(),
            api => _reads.ListLocationsAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<PanelConnectionTestResult> TestServerConnectionAsync(
        PanelTestConnectionContext context,
        CancellationToken ct)
    {
        return OnPanelAsync(
            context.Server,
            PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured),
            api => _reads.TestConnectionAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<PanelAccountListResult> ListServersAsync(PanelListAccountsContext context, CancellationToken ct)
    {
        return OnPanelAsync(
            context.Server,
            PanelAccountListResult.Refused(PanelRefusalReason.AccessDenied),
            api => _reads.ListServersAsync(api, context.Cursor, ct));
    }

    /// <summary>
    /// Builds the answer of an operation that returns no value when the saved server cannot be called.
    /// </summary>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    private static PanelActionResult DeniedAction()
    {
        return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>
    /// Builds the answer of an operation that returns a value when the saved server cannot be called.
    /// </summary>
    /// <typeparam name="T">The kind of value the operation answers.</typeparam>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    private static ValueResult<T, PanelRefusalReason> Denied<T>()
        where T : class
    {
        return ValueResult<T, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>
    /// Reads the location setting.
    /// </summary>
    /// <returns>The location id without surrounding spaces, or <see langword="null"/> when the setting is empty.</returns>
    private string? ConfiguredLocation()
    {
        return GetConfig(SolusConfigKeys.Location)?.Trim();
    }

    /// <summary>
    /// Runs an operation against the panel a saved server points to.
    /// </summary>
    /// <typeparam name="TResult">The kind of answer the operation gives.</typeparam>
    /// <param name="server">The server record the host saved.</param>
    /// <param name="unusable">
    /// The answer when the record cannot be called: no token, no SSL, or a host name that is not a plain host. Nothing
    /// is sent then.
    /// </param>
    /// <param name="run">The operation.</param>
    /// <returns>The answer of the operation, or <paramref name="unusable"/>.</returns>
    private Task<TResult> OnPanelAsync<TResult>(
        PanelServerConnection server,
        TResult unusable,
        Func<ISolusApi, Task<TResult>> run)
    {
        var endpoint = SolusEndpoint.TryCreate(server);
        return endpoint is null
            ? Task.FromResult(unusable)
            : run(new SolusApiClient(_transport.CreateClient(), endpoint, _time, Logger, SolusLimits.Default));
    }
}
