using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Infrastructure;

/// <summary>
/// What a partial failure, an unknown outcome or an echoing panel reveals: the token and the root password never reach
/// an address, an exception message or a log line, a create the panel accepted is never sent twice, and the plugin never
/// takes the certificate check of the host's transport into its own hands.
/// </summary>
public sealed class SolusSecretsTests
{
    /// <summary>
    /// The texts in the plugin source that would replace or switch off the certificate check of the host's transport.
    /// </summary>
    private static readonly string[] CertificateOverrides =
    [
        "ServerCertificateCustomValidationCallback",
        "RemoteCertificateValidationCallback",
        "DangerousAcceptAnyServerCertificateValidator",
        "CertificateChainPolicy",
        "new HttpClientHandler",
        "new SocketsHttpHandler",
        "new HttpClient(",
    ];

    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// A create the panel accepted but whose answer cannot be read leaves the outcome unknown: it throws with a message
    /// that holds neither the token nor the password, and the retry finds the server instead of creating a second one.
    /// </summary>
    [Fact]
    public async Task Create_AcceptedButAnswerUnreadable_RetryFindsTheServerAndNothingLeaks()
    {
        var calls = 0;
        Harness.Panel.Override = request =>
        {
            if (request.Method == HttpMethod.Post && calls++ == 0)
            {
                Harness.Panel.AddServer("web-0142", serviceId: ProviderHarness.ServiceId);
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = new StringContent("{\"data\":") };
            }

            return null;
        };

        var thrown = await Assert.ThrowsAsync<SolusApiException>(
            () => Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));
        var retry = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.DoesNotContain(ProviderHarness.SamplePassword, thrown.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeSolus.Token, thrown.Message, StringComparison.Ordinal);
        Assert.Null(thrown.InnerException);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Equal(1, Harness.Panel.Count(HttpMethod.Post, "servers"));
        Assert.Single(Harness.Panel.Servers);
        Assert.False(Harness.LogHoldsAny(FakeSolus.Token, ProviderHarness.SamplePassword));
    }

    /// <summary>
    /// A panel error that echoes the submitted password is thrown with a message that does not hold it, and the body is
    /// never logged.
    /// </summary>
    [Fact]
    public async Task Create_ServerErrorEchoingThePassword_ThrowsWithoutIt()
    {
        Harness.Panel.Override = request => request.Method == HttpMethod.Post
            ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent($"{{\"message\":\"bad password {ProviderHarness.SamplePassword}\"}}"),
            }
            : null;

        var thrown = await Assert.ThrowsAsync<SolusApiException>(
            () => Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.DoesNotContain(ProviderHarness.SamplePassword, thrown.Message, StringComparison.Ordinal);
        Assert.False(Harness.LogHoldsAny(ProviderHarness.SamplePassword));
    }

    /// <summary>
    /// A reset whose answer cannot be read is thrown with a message that holds no password the panel may have generated.
    /// </summary>
    [Fact]
    public async Task ResetRootPassword_UnreadableAnswer_ThrowsWithoutThePassword()
    {
        var server = Harness.Panel.AddServer("web-0142");
        Harness.Panel.Override = request => request.Path.EndsWith("/reset_password", StringComparison.Ordinal)
            ? new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($"{{\"data\":{{\"password\":\"{FakeSolus.GeneratedPassword}\""),
            }
            : null;

        var thrown = await Assert.ThrowsAsync<SolusApiException>(
            () => Harness.Provider.ResetRootPasswordAsync(
                new PanelChangePasswordContext(
                    ProviderHarness.Server(),
                    ProviderHarness.Service(ProviderHarness.Reference(server)),
                    "Ignored-1"),
                CancellationToken.None));

        Assert.DoesNotContain(FakeSolus.GeneratedPassword, thrown.Message, StringComparison.Ordinal);
        Assert.Null(thrown.InnerException);
        Assert.False(Harness.LogHoldsAny(FakeSolus.GeneratedPassword));
    }

    /// <summary>
    /// The token and the root password travel only in the authorization header and the JSON body, never in an address.
    /// </summary>
    [Fact]
    public async Task Requests_KeepTheTokenAndThePasswordOutOfTheAddress()
    {
        var server = Harness.Panel.AddServer("web-0143");
        await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);
        await Harness.Provider.RebuildServerAsync(
            new VirtualServerRebuildContext(
                ProviderHarness.Server(),
                ProviderHarness.Service(ProviderHarness.Reference(server)),
                "153",
                ProviderHarness.SamplePassword),
            CancellationToken.None);

        Assert.NotEmpty(Harness.Panel.Requests);
        foreach (var request in Harness.Panel.Requests)
        {
            var address = request.Path + "?" + request.RawQuery;
            Assert.DoesNotContain(FakeSolus.Token, address, StringComparison.Ordinal);
            Assert.DoesNotContain(ProviderHarness.SamplePassword, address, StringComparison.Ordinal);
            Assert.DoesNotContain(FakeSolus.GeneratedPassword, address, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The plugin sends every request on the client of the host's transport and never builds its own handler or replaces
    /// the certificate check, so a self-signed panel cannot be trusted by a switch inside the plugin.
    /// </summary>
    [Fact]
    public void Source_NeverReplacesTheCertificateCheck()
    {
        var sources = Directory.GetFiles(RepositoryFiles.ProjectFilePath(), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

        var offences = sources
            .SelectMany(path => CertificateOverrides
                .Where(text => File.ReadAllText(path).Contains(text, StringComparison.Ordinal))
                .Select(text => $"{Path.GetFileName(path)}: {text}"))
            .ToList();

        Assert.Empty(offences);
    }
}
