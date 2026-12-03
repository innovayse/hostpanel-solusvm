using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Application;

/// <summary>
/// The create: what it sends, what it answers, how a retry finds the earlier attempt, and how a refusal or an unknown
/// outcome is answered.
/// </summary>
public sealed class SolusCreateTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// A create sends the documented members (name, description with the service marker, password, plan, location, os)
    /// and answers the new reference and the addresses, with no generated password because the panel set the one asked for.
    /// </summary>
    [Fact]
    public async Task Create_NewServer_SendsTheDocumentedBodyAndAnswersTheReference()
    {
        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var created = Assert.Single(Harness.Panel.Servers);
        Assert.Equal(ProviderHarness.Reference(created), result.Value!.ProvisioningRef);
        Assert.Equal("192.0.2.10", result.Value.IpAddress);
        Assert.Equal("2001:db8::10", result.Value.Ipv6Address);
        Assert.Null(result.Value.GeneratedPassword);
        Assert.False(result.Value.PasswordUnknown);

        var post = Assert.Single(Harness.Panel.Requests, request => request.Method == HttpMethod.Post);
        using var body = JsonDocument.Parse(post.Body);
        Assert.Equal("web-0142", body.RootElement.GetProperty("name").GetString());
        Assert.Equal("hostpanel-service-42", body.RootElement.GetProperty("description").GetString());
        Assert.Equal(ProviderHarness.SamplePassword, body.RootElement.GetProperty("password").GetString());
        Assert.Equal(FakeSolus.SmallPlanId, body.RootElement.GetProperty("plan").GetInt32());
        Assert.Equal(FakeSolus.LocationId, body.RootElement.GetProperty("location").GetInt32());
        Assert.Equal(FakeSolus.UbuntuVersionId, body.RootElement.GetProperty("os").GetInt32());
        Assert.False(body.RootElement.TryGetProperty("user_data", out _));
    }

    /// <summary>
    /// A retry after a lost answer finds the server the first call created, by its name and service marker, and does not
    /// create a second paid server.
    /// </summary>
    [Fact]
    public async Task Create_RetryAfterTimeout_DoesNotCreateTwice()
    {
        var calls = 0;
        Harness.Panel.Override = request =>
        {
            // The first create reaches the panel, but its answer is lost on the way back.
            if (request.Method == HttpMethod.Post && calls++ == 0)
            {
                Harness.Panel.AddServer("web-0142", serviceId: ProviderHarness.ServiceId);
                return new HttpResponseMessage(HttpStatusCode.GatewayTimeout) { Content = new StringContent("<html>timeout</html>") };
            }

            return null;
        };

        await Assert.ThrowsAsync<SolusApiException>(
            () => Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));
        var retry = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Single(Harness.Panel.Servers);
        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, "servers"));
        Assert.Equal(ProviderHarness.Reference(Harness.Panel.Servers[0]), retry.Value!.ProvisioningRef);
    }

    /// <summary>
    /// A server that holds the name but not the marker of this service is someone else's: the name is refused and
    /// nothing is created.
    /// </summary>
    [Fact]
    public async Task Create_NameTakenByAnotherServer_IsNameInvalid()
    {
        Harness.Panel.AddServer("web-0142");

        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.NameInvalid, result.Reason);
        Assert.Equal(0, Harness.Panel.Count(HttpMethod.Post, "servers"));
    }

    /// <summary>
    /// A server whose name only contains the wanted name is not taken for the earlier attempt, because the panel's search
    /// matching is not documented.
    /// </summary>
    [Fact]
    public async Task Create_SimilarNameOnly_CreatesTheServer()
    {
        Harness.Panel.AddServer("web-01420", serviceId: ProviderHarness.ServiceId);

        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(2, Harness.Panel.Servers.Count);
    }

    /// <summary>
    /// A quota or capacity refusal arrives as HTTP 422, which the documentation does not tell from other validation
    /// errors: the create is refused with Other, no server exists, and the panel's message is not logged.
    /// </summary>
    [Fact]
    public async Task Create_QuotaRefusal_IsRefusedWithOtherAndCreatesNothing()
    {
        Harness.Panel.Override = request => request.Method == HttpMethod.Post
            ? new HttpResponseMessage(HttpStatusCode.UnprocessableEntity)
            {
                Content = new StringContent("{\"message\":\"limit of servers SECRET-HINT reached\",\"errors\":{}}"),
            }
            : null;

        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Empty(Harness.Panel.Servers);
        Assert.False(Harness.LogHoldsAny("SECRET-HINT"));
    }

    /// <summary>
    /// A panel that cannot be reached leaves the outcome unknown: the create throws, so the host keeps the service pending
    /// and never reports it active.
    /// </summary>
    [Fact]
    public async Task Create_PanelUnreachable_Throws()
    {
        Harness.Panel.Override = _ => throw new HttpRequestException("connection refused to panel.example.test:443");

        var thrown = await Assert.ThrowsAsync<SolusApiException>(
            () => Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.DoesNotContain("panel.example.test", thrown.Message, StringComparison.Ordinal);
        Assert.Null(thrown.InnerException);
    }

    /// <summary>
    /// A plan or an image the panel does not list is refused before anything is created.
    /// </summary>
    /// <param name="plan">The plan id.</param>
    /// <param name="image">The image id.</param>
    /// <param name="reason">The expected reason.</param>
    [Theory]
    [InlineData("77", "152", PanelRefusalReason.PackageUnknown)]
    [InlineData("13", "152", PanelRefusalReason.PackageUnknown)]
    [InlineData("small", "152", PanelRefusalReason.PackageUnknown)]
    [InlineData("11", "999", PanelRefusalReason.ImageUnknown)]
    [InlineData("11", "ubuntu", PanelRefusalReason.ImageUnknown)]
    public async Task Create_UnknownPlanOrImage_IsRefused(string plan, string image, PanelRefusalReason reason)
    {
        var result = await Harness.Provider.CreateServerAsync(
            ProviderHarness.Create(plan: plan, image: image),
            CancellationToken.None);

        Assert.Equal(reason, result.Reason);
        Assert.Empty(Harness.Panel.Servers);
    }

    /// <summary>
    /// An SSH key is sent as cloud-init user data for root.
    /// </summary>
    [Fact]
    public async Task Create_WithSshKey_SendsUserData()
    {
        const string key = "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAISampleKeyOnly client@example.test";

        await Harness.Provider.CreateServerAsync(ProviderHarness.Create(sshKey: key), CancellationToken.None);

        var userData = Assert.Single(Harness.Panel.Servers).UserData;
        Assert.NotNull(userData);
        Assert.StartsWith("#cloud-config\n", userData, StringComparison.Ordinal);
        Assert.Contains(key, userData, StringComparison.Ordinal);
    }

    /// <summary>
    /// A server record saved without SSL is never called, so the token never travels in clear text.
    /// </summary>
    [Fact]
    public async Task Create_ServerWithoutSsl_SendsNothing()
    {
        var context = ProviderHarness.Create() with { Server = ProviderHarness.Server(useSsl: false) };

        var result = await Harness.Provider.CreateServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>
    /// The token and the root password never reach a log line or the printed result.
    /// </summary>
    [Fact]
    public async Task Create_NeverLogsTheTokenOrThePassword()
    {
        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.False(Harness.LogHoldsAny(FakeSolus.Token, ProviderHarness.SamplePassword));
        Assert.DoesNotContain(ProviderHarness.SamplePassword, ProviderHarness.Create().ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(FakeSolus.Token, result.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    /// A location the host chose replaces the setting, and one that is not an id is refused before anything is sent.
    /// </summary>
    [Fact]
    public async Task Create_HostLocation_ReplacesTheSetting()
    {
        var chosen = await Harness.Provider.CreateServerAsync(
            ProviderHarness.Create() with { LocationId = "4" },
            CancellationToken.None);
        var bad = await Harness.Provider.CreateServerAsync(
            ProviderHarness.Create(name: "web-0143") with { LocationId = "../servers" },
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, chosen.Outcome);
        var post = Assert.Single(Harness.Panel.Requests, request => request.Method == HttpMethod.Post);
        using var body = JsonDocument.Parse(post.Body);
        Assert.Equal(4, body.RootElement.GetProperty("location").GetInt32());
        Assert.Equal(PanelRefusalReason.Other, bad.Reason);
    }
}
