using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Application;

/// <summary>
/// The promises of <see cref="IVirtualServerPlugin"/> that the compiler cannot see, checked with the SDK's own
/// <see cref="VirtualServerContract"/> against the fake panel.
/// </summary>
public sealed class SolusContractTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// A repeated create creates one server and answers the same reference every time.
    /// </summary>
    [Fact]
    public async Task Create_Repeated_CreatesOnceAndKeepsTheReference()
    {
        var first = await VirtualServerContract.AssertCreateIsIdempotentAsync(
            Harness.Provider,
            ProviderHarness.Create(),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, "servers"));
        Assert.Single(Harness.Panel.Servers);
    }

    /// <summary>
    /// A repeated start starts once.
    /// </summary>
    [Fact]
    public async Task Start_Repeated_StartsOnce()
    {
        var server = Harness.Panel.AddServer("web-0142", "stopped");

        await VirtualServerContract.AssertStartIsIdempotentAsync(Harness.Provider, ProviderHarness.On(server), 3, CancellationToken.None);

        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/start"));
    }

    /// <summary>
    /// A repeated power off powers off once.
    /// </summary>
    [Fact]
    public async Task PowerOff_Repeated_PowersOffOnce()
    {
        var server = Harness.Panel.AddServer("web-0142");

        await VirtualServerContract.AssertPowerOffIsIdempotentAsync(Harness.Provider, ProviderHarness.On(server), 3, CancellationToken.None);

        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/stop"));
    }

    /// <summary>
    /// A repeated stop stops once.
    /// </summary>
    [Fact]
    public async Task Stop_Repeated_StopsOnce()
    {
        var server = Harness.Panel.AddServer("web-0142");

        await VirtualServerContract.AssertStopIsIdempotentAsync(Harness.Provider, ProviderHarness.On(server), 3, CancellationToken.None);

        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/stop"));
    }

    /// <summary>
    /// A repeated suspend powers off once and keeps the mark.
    /// </summary>
    [Fact]
    public async Task Suspend_Repeated_SuspendsOnce()
    {
        var server = Harness.Panel.AddServer("web-0142");

        await VirtualServerContract.AssertSuspendIsIdempotentAsync(
            Harness.Provider,
            new PanelSuspendContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.Reference(server)), "overdue"),
            3,
            CancellationToken.None);

        Assert.True(await Harness.IsMarkedAsync(server, SolusMark.Suspended));
        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/stop"));
    }

    /// <summary>
    /// A repeated unsuspend lifts the suspension once.
    /// </summary>
    [Fact]
    public async Task Unsuspend_Repeated_UnsuspendsOnce()
    {
        var server = Harness.Panel.AddServer("web-0142", "stopped");
        await Harness.MarkAsync(server, SolusMark.Suspended);

        await VirtualServerContract.AssertUnsuspendIsIdempotentAsync(Harness.Provider, ProviderHarness.On(server), 3, CancellationToken.None);

        Assert.False(await Harness.IsMarkedAsync(server, SolusMark.Suspended));
    }

    /// <summary>
    /// A repeated terminate deletes once and then answers that the server is already gone.
    /// </summary>
    [Fact]
    public async Task Terminate_Repeated_DeletesOnce()
    {
        var server = Harness.Panel.AddServer("web-0142");

        await VirtualServerContract.AssertTerminateIsIdempotentAsync(
            Harness.Provider,
            new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.Reference(server)), "cancelled"),
            3,
            CancellationToken.None);

        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Delete, $"servers/{server.Id}"));
    }

    /// <summary>
    /// A repeated plan change resizes once.
    /// </summary>
    [Fact]
    public async Task ChangePlan_Repeated_ResizesOnce()
    {
        var server = Harness.Panel.AddServer("web-0142");

        await VirtualServerContract.AssertChangePlanIsIdempotentAsync(
            Harness.Provider,
            new PanelChangePackageContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.Reference(server)), new PanelPackage("12")),
            3,
            CancellationToken.None);

        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/resize"));
    }

    /// <summary>
    /// A reference the panel does not hold is NotFound for every operation and AlreadyApplied for a terminate.
    /// </summary>
    [Fact]
    public async Task UnknownServer_IsNotFound()
    {
        await VirtualServerContract.AssertUnknownServerIsNotFoundAsync(
            Harness.Provider,
            ProviderHarness.OnUnknown(),
            new PanelPackage("12"),
            "152",
            CancellationToken.None);
    }

    /// <summary>
    /// The catalogue is well formed: ids unique and not empty.
    /// </summary>
    [Fact]
    public async Task Catalog_IsWellFormed()
    {
        await VirtualServerContract.AssertCatalogIsWellFormedAsync(
            Harness.Provider,
            new VirtualServerCatalogContext(ProviderHarness.Server()),
            CancellationToken.None);
    }

    /// <summary>
    /// A suspended server is not started.
    /// </summary>
    [Fact]
    public async Task SuspendedServer_IsNotStarted()
    {
        var server = Harness.Panel.AddServer("web-0142", "stopped");
        await Harness.MarkAsync(server, SolusMark.Suspended);

        await VirtualServerContract.AssertSuspendedServerIsNotStartedAsync(
            Harness.Provider,
            ProviderHarness.On(server),
            CancellationToken.None);
    }
}
