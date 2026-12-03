using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Infrastructure;

/// <summary>
/// What the API client sends and how it treats answers that are not a clear refusal.
/// </summary>
public sealed class SolusApiClientTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// Every request goes over HTTPS to the saved host below <c>/api/v1/</c> with the bearer token.
    /// </summary>
    [Fact]
    public async Task Requests_GoToThePanelOverHttpsWithTheBearerToken()
    {
        var server = Harness.Panel.AddServer("web-0142");

        await Harness.Provider.GetServerUsageAsync(ProviderHarness.On(server), CancellationToken.None);

        var request = Assert.Single(Harness.Panel.Requests);
        Assert.Equal("https", request.Scheme);
        Assert.Equal(ProviderHarness.Host, request.Host);
        Assert.Equal(443, request.Port);
        Assert.Equal($"/api/v1/servers/{server.Id}", request.Path);
        Assert.Equal("Bearer " + FakeSolus.Token, request.Authorization);
    }

    /// <summary>
    /// A rate limit and a server error are thrown with their kind, never turned into an outcome.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="kind">The expected kind.</param>
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, SolusApiFailureKind.RateLimited)]
    [InlineData(HttpStatusCode.InternalServerError, SolusApiFailureKind.ServerError)]
    [InlineData(HttpStatusCode.BadRequest, SolusApiFailureKind.Unexpected)]
    public async Task TransientAnswers_AreThrown(HttpStatusCode status, SolusApiFailureKind kind)
    {
        var server = Harness.Panel.AddServer("web-0142");
        Harness.Panel.Override = _ => FakeSolus.Error(status);

        var thrown = await Assert.ThrowsAsync<SolusApiException>(
            () => Harness.Provider.StartServerAsync(ProviderHarness.On(server), CancellationToken.None));

        Assert.Equal(kind, thrown.Kind);
    }

    /// <summary>
    /// A redirect is thrown and never followed, so the token never reaches another address.
    /// </summary>
    [Fact]
    public async Task Redirect_IsThrown()
    {
        var server = Harness.Panel.AddServer("web-0142");
        Harness.Panel.Override = _ =>
        {
            var answer = new HttpResponseMessage(HttpStatusCode.Found);
            answer.Headers.Location = new Uri("https://elsewhere.example.test/");
            return answer;
        };

        await Assert.ThrowsAsync<SolusApiException>(
            () => Harness.Provider.StartServerAsync(ProviderHarness.On(server), CancellationToken.None));
        Assert.Single(Harness.Panel.Requests);
    }

    /// <summary>
    /// A wrong token is a refusal with AccessDenied, and the token is in no log line.
    /// </summary>
    [Fact]
    public async Task WrongToken_IsAccessDeniedAndNotLogged()
    {
        var context = ProviderHarness.Create() with { Server = ProviderHarness.Server(token: "wrong-SECRET-token") };

        var result = await Harness.Provider.CreateServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.False(Harness.LogHoldsAny("wrong-SECRET-token"));
    }
}
