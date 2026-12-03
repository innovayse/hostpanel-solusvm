using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Application;

/// <summary>
/// Start, stop, restart, the forced power off of a suspension, and the waits that follow them.
/// </summary>
public sealed class SolusPowerTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// A start of a stopped server sends the start action and waits until the panel shows it started.
    /// </summary>
    [Fact]
    public async Task Start_StoppedServer_StartsIt()
    {
        var server = Harness.Panel.AddServer("web-0142", "stopped");

        var result = await Harness.Provider.StartServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal("started", server.Status);
        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/start"));
    }

    /// <summary>
    /// A start of a running server sends nothing and is already applied.
    /// </summary>
    [Fact]
    public async Task Start_RunningServer_IsAlreadyApplied()
    {
        var server = Harness.Panel.AddServer("web-0142");

        var result = await Harness.Provider.StartServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(0, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/start"));
    }

    /// <summary>
    /// A start of a suspended server is refused with AccessDenied and sends nothing.
    /// </summary>
    [Fact]
    public async Task Start_SuspendedServer_IsAccessDenied()
    {
        var server = Harness.Panel.AddServer("web-0142", "stopped");
        await Harness.MarkAsync(server, SolusMark.Suspended);

        var result = await Harness.Provider.StartServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Equal(0, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/start"));
    }

    /// <summary>
    /// A stop sends a clean shutdown (<c>force</c> false).
    /// </summary>
    [Fact]
    public async Task Stop_RunningServer_SendsACleanShutdown()
    {
        var server = Harness.Panel.AddServer("web-0142");

        var result = await Harness.Provider.StopServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var stop = Assert.Single(Harness.Panel.Requests, request => request.Path.EndsWith("/stop", StringComparison.Ordinal));
        using var body = JsonDocument.Parse(stop.Body);
        Assert.False(body.RootElement.GetProperty("force").GetBoolean());
    }

    /// <summary>
    /// A power off sends the stop action with <c>force</c> true, and a repeat sends nothing more.
    /// </summary>
    [Fact]
    public async Task PowerOff_RunningServer_SendsAForcedStop()
    {
        var server = Harness.Panel.AddServer("web-0142");

        var result = await Harness.Provider.PowerOffServerAsync(ProviderHarness.On(server), CancellationToken.None);
        var repeat = await Harness.Provider.PowerOffServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        var stop = Assert.Single(Harness.Panel.Requests, request => request.Path.EndsWith("/stop", StringComparison.Ordinal));
        using var body = JsonDocument.Parse(stop.Body);
        Assert.True(body.RootElement.GetProperty("force").GetBoolean());
    }

    /// <summary>
    /// A power off of a server that does not exist is NotFound, and sends no stop.
    /// </summary>
    [Fact]
    public async Task PowerOff_UnknownServer_IsNotFound()
    {
        var server = Harness.Panel.AddServer("web-0142");
        var context = ProviderHarness.On(server);
        Harness.Panel.Servers.Remove(server);

        var result = await Harness.Provider.PowerOffServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
        Assert.Equal(0, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/stop"));
    }

    /// <summary>
    /// A stop the panel accepted and has not shown after the bounded wait is answered Pending, and the clock shows the wait
    /// stayed within ninety seconds.
    /// </summary>
    [Fact]
    public async Task Stop_ChangeNotShownInTime_IsPending()
    {
        var server = Harness.Panel.AddServer("web-0142");
        Harness.Panel.SlowReads = 1000;

        var result = await Harness.Provider.StopServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, result.Outcome);
        Assert.True(Harness.Clock.Elapsed <= TimeSpan.FromSeconds(90));
    }

    /// <summary>
    /// A server that is processing a task is not acted on: the call throws, so the host retries later.
    /// </summary>
    [Fact]
    public async Task Start_ProcessingServer_Throws()
    {
        var server = Harness.Panel.AddServer("web-0142", "processing");
        server.IsProcessing = true;

        await Assert.ThrowsAsync<SolusApiException>(
            () => Harness.Provider.StartServerAsync(ProviderHarness.On(server), CancellationToken.None));
    }

    /// <summary>
    /// A restart of a running server sends the restart action.
    /// </summary>
    [Fact]
    public async Task Reboot_RunningServer_Restarts()
    {
        var server = Harness.Panel.AddServer("web-0142");

        var result = await Harness.Provider.RebootServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/restart"));
    }

    /// <summary>
    /// A restart of a stopped server is refused with Other, because it would have to be started instead.
    /// </summary>
    [Fact]
    public async Task Reboot_StoppedServer_IsRefused()
    {
        var server = Harness.Panel.AddServer("web-0142", "stopped");

        var result = await Harness.Provider.RebootServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
    }

    /// <summary>
    /// A suspend sets the mark and powers the server off at once (<c>force</c> true); a repeat changes nothing.
    /// </summary>
    [Fact]
    public async Task Suspend_RunningServer_MarksAndPowersOff()
    {
        var server = Harness.Panel.AddServer("web-0142");
        var context = new PanelSuspendContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.Reference(server)), "overdue");

        var first = await Harness.Provider.SuspendServerAsync(context, CancellationToken.None);
        var second = await Harness.Provider.SuspendServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.True(await Harness.IsMarkedAsync(server, SolusMark.Suspended));
        var stop = Assert.Single(Harness.Panel.Requests, request => request.Path.EndsWith("/stop", StringComparison.Ordinal));
        using var body = JsonDocument.Parse(stop.Body);
        Assert.True(body.RootElement.GetProperty("force").GetBoolean());
    }

    /// <summary>
    /// An unsuspend clears the mark and leaves the server off.
    /// </summary>
    [Fact]
    public async Task Unsuspend_SuspendedServer_ClearsTheMarkOnly()
    {
        var server = Harness.Panel.AddServer("web-0142", "stopped");
        await Harness.MarkAsync(server, SolusMark.Suspended);

        var result = await Harness.Provider.UnsuspendServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.False(await Harness.IsMarkedAsync(server, SolusMark.Suspended));
        Assert.Equal("stopped", server.Status);
    }
}
