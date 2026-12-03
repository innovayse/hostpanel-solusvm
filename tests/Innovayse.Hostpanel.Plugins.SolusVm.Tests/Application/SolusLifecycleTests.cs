using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Application;

/// <summary>
/// Rebuild, root password reset, plan change and terminate.
/// </summary>
public sealed class SolusLifecycleTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// Builds a rebuild of a server.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="image">The OS image version id.</param>
    /// <returns>The context.</returns>
    private static VirtualServerRebuildContext Rebuild(FakeServer server, string image = "153")
    {
        return new VirtualServerRebuildContext(
            ProviderHarness.Server(),
            ProviderHarness.Service(ProviderHarness.Reference(server)),
            image,
            ProviderHarness.SamplePassword);
    }

    /// <summary>
    /// Builds a terminate of a reference.
    /// </summary>
    /// <param name="reference">The reference.</param>
    /// <returns>The context.</returns>
    private static PanelTerminateContext Terminate(string reference)
    {
        return new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.Service(reference), "cancelled");
    }

    /// <summary>
    /// A rebuild reinstalls the server from the image, then resets the root password and answers the password the panel
    /// generated, because the reinstall call takes no password.
    /// </summary>
    [Fact]
    public async Task Rebuild_Server_ReinstallsAndAnswersTheGeneratedPassword()
    {
        var server = Harness.Panel.AddServer("web-0142");

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(FakeSolus.GeneratedPassword, result.Value!.GeneratedPassword);
        Assert.Equal(FakeSolus.DebianVersionId, server.OsVersionId);
        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/reinstall"));
        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/reset_password"));
        Assert.False(await Harness.IsMarkedAsync(server, SolusMark.Reinstalling));
        Assert.False(Harness.LogHoldsAny(FakeSolus.GeneratedPassword));
        Assert.DoesNotContain(FakeSolus.GeneratedPassword, result.Value.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The reset sends <c>send_password_to_current_user</c> false, so the panel does not mail the password to the
    /// token's own user as well.
    /// </summary>
    [Fact]
    public async Task ResetRootPassword_Server_DoesNotMailTheTokenUser()
    {
        var server = Harness.Panel.AddServer("web-0142");

        var result = await Harness.Provider.ResetRootPasswordAsync(
            new PanelChangePasswordContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.Reference(server)), "Ignored-1"),
            CancellationToken.None);

        Assert.Equal(FakeSolus.GeneratedPassword, result.Value!.GeneratedPassword);
        var reset = Assert.Single(Harness.Panel.Requests, request => request.Path.EndsWith("/reset_password", StringComparison.Ordinal));
        using var body = JsonDocument.Parse(reset.Body);
        Assert.False(body.RootElement.GetProperty("send_password_to_current_user").GetBoolean());
    }

    /// <summary>
    /// A reinstall that does not end within the wait is thrown and keeps its mark; the host's retry does not send the
    /// reinstall again, waits for the server to settle and answers the reset password.
    /// </summary>
    [Fact]
    public async Task Rebuild_RetryAfterUnfinishedReinstall_DoesNotEraseTwice()
    {
        var server = Harness.Panel.AddServer("web-0142");
        Harness.Panel.SlowReads = 1000;

        await Assert.ThrowsAsync<SolusApiException>(
            () => Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None));
        Assert.True(await Harness.IsMarkedAsync(server, SolusMark.Reinstalling));

        Harness.Panel.SlowReads = 0;
        Harness.Panel.SettleAll();
        var retry = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, retry.Outcome);
        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/reinstall"));
        Assert.False(await Harness.IsMarkedAsync(server, SolusMark.Reinstalling));
    }

    /// <summary>
    /// A rebuild from an image the panel does not list is refused and sends no reinstall.
    /// </summary>
    [Fact]
    public async Task Rebuild_UnknownImage_IsImageUnknown()
    {
        var server = Harness.Panel.AddServer("web-0142");

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server, "999"), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.ImageUnknown, result.Reason);
        Assert.Equal(0, Harness.Panel.Count(HttpMethod.Post, $"servers/{server.Id}/reinstall"));
    }

    /// <summary>
    /// A terminate deletes the server and waits until the panel no longer holds it.
    /// </summary>
    [Fact]
    public async Task Terminate_Server_DeletesIt()
    {
        var server = Harness.Panel.AddServer("web-0142");
        await Harness.MarkAsync(server, SolusMark.Suspended);

        var result = await Harness.Provider.TerminateServerAsync(Terminate(ProviderHarness.Reference(server)), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Empty(Harness.Panel.Servers);
        Assert.False(await Harness.IsMarkedAsync(server, SolusMark.Suspended));
    }

    /// <summary>
    /// A terminate of a server the panel no longer holds is a success (AlreadyApplied) and sends no delete.
    /// </summary>
    [Fact]
    public async Task Terminate_MissingServer_IsAlreadyApplied()
    {
        var result = await Harness.Provider.TerminateServerAsync(Terminate("99999"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.DoesNotContain(Harness.Panel.Requests, request => request.Method == HttpMethod.Delete);
    }

    /// <summary>
    /// A 404 that is not the panel's JSON (a proxy's page) is never taken for a missing server: the terminate throws, so
    /// a server that may still be billed is never reported deleted.
    /// </summary>
    [Fact]
    public async Task Terminate_ProxyNotFoundPage_Throws()
    {
        var server = Harness.Panel.AddServer("web-0142");
        Harness.Panel.Override = _ => new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("<html>404</html>") };

        await Assert.ThrowsAsync<SolusApiException>(
            () => Harness.Provider.TerminateServerAsync(Terminate(ProviderHarness.Reference(server)), CancellationToken.None));
        Assert.Single(Harness.Panel.Servers);
    }

    /// <summary>
    /// A plan change sends a resize that keeps the disk and is already applied on a repeat.
    /// </summary>
    [Fact]
    public async Task ChangePlan_Server_ResizesKeepingTheDisk()
    {
        var server = Harness.Panel.AddServer("web-0142");
        var context = new PanelChangePackageContext(
            ProviderHarness.Server(),
            ProviderHarness.Service(ProviderHarness.Reference(server)),
            new PanelPackage("12"));

        var first = await Harness.Provider.ChangePlanAsync(context, CancellationToken.None);
        var second = await Harness.Provider.ChangePlanAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(FakeSolus.LargePlanId, server.PlanId);
        var resize = Assert.Single(Harness.Panel.Requests, request => request.Path.EndsWith("/resize", StringComparison.Ordinal));
        using var body = JsonDocument.Parse(resize.Body);
        Assert.Equal(FakeSolus.LargePlanId, body.RootElement.GetProperty("plan_id").GetInt32());
        Assert.True(body.RootElement.GetProperty("preserve_disk").GetBoolean());
    }
}
