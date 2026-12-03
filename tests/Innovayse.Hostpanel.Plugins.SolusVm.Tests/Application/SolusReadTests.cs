using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Application;

/// <summary>
/// The catalogue, usage, console, listing and connection test.
/// </summary>
public sealed class SolusReadTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// Gets the catalogue context of the sample panel.
    /// </summary>
    private static VirtualServerCatalogContext Catalog { get; } = new(ProviderHarness.Server());

    /// <summary>
    /// The plans are every visible plan of every page, named by id and shown by the panel's name, with cores, memory and disk in bytes.
    /// </summary>
    [Fact]
    public async Task ListPlans_ReadsEveryPageAndLeavesHiddenPlansOut()
    {
        var result = await Harness.Provider.ListPlansAsync(Catalog, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(new[] { "11", "12" }, result.Value!.Select(plan => plan.Name).ToArray());
        Assert.Equal(new[] { "Small", "Large" }, result.Value!.Select(plan => plan.DisplayName).ToArray());
        var small = result.Value![0];
        Assert.Equal(1, small.CpuCores);
        Assert.Equal(1073741824L, small.MemoryBytes);
        Assert.Equal(20L * 1024 * 1024 * 1024, small.DiskBytes);
        Assert.Equal(2, Harness.Panel.Count(HttpMethod.Get, "plans"));
    }

    /// <summary>
    /// The images are the visible OS image versions, named by image and version.
    /// </summary>
    [Fact]
    public async Task ListImages_AreTheVisibleVersions()
    {
        var result = await Harness.Provider.ListImagesAsync(Catalog, CancellationToken.None);

        Assert.Equal(
            new[] { ("152", "Ubuntu 24.04"), ("153", "Debian 12") },
            result.Value!.Select(image => (image.Id, image.Name)).ToArray());
    }

    /// <summary>
    /// The locations carry the plans each offers.
    /// </summary>
    [Fact]
    public async Task ListLocations_CarryTheirPlans()
    {
        var result = await Harness.Provider.ListLocationsAsync(Catalog, CancellationToken.None);

        var first = result.Value![0];
        Assert.Equal("3", first.Id);
        Assert.Equal("Sample City", first.Name);
        Assert.Equal(new[] { "11", "12" }, first.AvailablePlans!.ToArray());
        Assert.Equal(2, result.Value!.Count);
    }

    /// <summary>
    /// The usage reports the power state, the processor load, the memory and disk of the server, the actual disk size
    /// and the traffic counted by the panel.
    /// </summary>
    [Fact]
    public async Task Usage_ReportsTheServerFigures()
    {
        var server = Harness.Panel.AddServer("web-0142");

        var result = await Harness.Provider.GetServerUsageAsync(ProviderHarness.On(server), CancellationToken.None);

        var usage = result.Value!;
        Assert.Equal(VirtualServerPowerState.Running, usage.State);
        Assert.Equal(12.0, usage.CpuPercent);
        Assert.Equal(1073741824L, usage.MemoryLimitBytes);
        Assert.Equal(5368709120L, usage.DiskUsedBytes);
        Assert.Equal(3000L, usage.BandwidthUsedBytes);
        Assert.Null(usage.BandwidthLimitBytes);
        Assert.Equal(ProviderHarness.Now, usage.ReadAt);
    }

    /// <summary>
    /// A suspended server is reported suspended.
    /// </summary>
    [Fact]
    public async Task Usage_SuspendedServer_IsSuspended()
    {
        var server = Harness.Panel.AddServer("web-0142", "stopped");
        await Harness.MarkAsync(server, SolusMark.Suspended);

        var result = await Harness.Provider.GetServerUsageAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(VirtualServerPowerState.Suspended, result.Value!.State);
    }

    /// <summary>
    /// The console is not offered, because the API answers no address a client could open safely, and the call sends no
    /// <c>vnc_up</c>.
    /// </summary>
    [Fact]
    public async Task Console_KnownServer_IsNotSupported()
    {
        var server = Harness.Panel.AddServer("web-0142");

        var result = await Harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.DoesNotContain(Harness.Panel.Requests, request => request.Path.EndsWith("/vnc_up", StringComparison.Ordinal));
    }

    /// <summary>
    /// Following the cursors lists every server once, by its id, name and plan.
    /// </summary>
    [Fact]
    public async Task ListServers_FollowingTheCursors_ListsEveryServerOnce()
    {
        for (var index = 0; index < 5; index++)
        {
            Harness.Panel.AddServer($"web-{index}");
        }

        var seen = new List<PanelAccount>();
        string? cursor = null;
        do
        {
            var page = await Harness.Provider.ListServersAsync(
                new PanelListAccountsContext(ProviderHarness.Server(), cursor),
                CancellationToken.None);
            seen.AddRange(page.Accounts);
            cursor = page.NextCursor;
        }
        while (cursor is not null);

        Assert.Equal(Harness.Panel.Servers.Select(ProviderHarness.Reference), seen.Select(account => account.ProvisioningRef));
        Assert.All(seen, account => Assert.Equal("11", account.PackageName));
    }

    /// <summary>
    /// A cursor this plugin cannot have handed out is refused before anything is sent.
    /// </summary>
    [Fact]
    public async Task ListServers_ForeignCursor_IsRefused()
    {
        var result = await Harness.Provider.ListServersAsync(
            new PanelListAccountsContext(ProviderHarness.Server(), "../../x"),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>
    /// The connection test answers Connected for the right token and AuthenticationFailed for a wrong one.
    /// </summary>
    [Fact]
    public async Task TestConnection_AnswersByToken()
    {
        var good = await Harness.Provider.TestServerConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);
        var bad = await Harness.Provider.TestServerConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server(token: "wrong-token")),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, good.Outcome);
        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, bad.Outcome);
    }

    /// <summary>
    /// The connection test of a panel that cannot be reached answers Unreachable and does not throw.
    /// </summary>
    [Fact]
    public async Task TestConnection_Unreachable_DoesNotThrow()
    {
        Harness.Panel.Override = _ => throw new HttpRequestException("refused");

        var result = await Harness.Provider.TestServerConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
    }
}
