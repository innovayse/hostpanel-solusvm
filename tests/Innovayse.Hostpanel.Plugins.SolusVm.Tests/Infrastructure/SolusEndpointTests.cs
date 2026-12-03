using Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Infrastructure;

/// <summary>
/// The endpoint built from a saved server record: HTTPS only, a plain host, the token kept out of every text.
/// </summary>
public sealed class SolusEndpointTests
{
    /// <summary>
    /// A record with SSL, a host and a token gives the panel's HTTPS root on the default port.
    /// </summary>
    [Fact]
    public void TryCreate_ValidRecord_UsesHttpsOnTheDefaultPort()
    {
        var endpoint = SolusEndpoint.TryCreate(ProviderHarness.Server());

        Assert.NotNull(endpoint);
        Assert.Equal(new Uri("https://panel.example.test/"), endpoint.BaseAddress);
        Assert.Equal(
            new Uri("https://panel.example.test/api/v1/servers?page=2"),
            endpoint.Resolve("servers", [new("page", "2")]));
    }

    /// <summary>
    /// A record without SSL, without a token, with a token that would break a header, or with a host that is not a
    /// plain host gets no endpoint, so nothing is sent.
    /// </summary>
    [Fact]
    public void TryCreate_UnsafeRecord_GivesNoEndpoint()
    {
        Assert.Null(SolusEndpoint.TryCreate(ProviderHarness.Server(useSsl: false)));
        Assert.Null(SolusEndpoint.TryCreate(ProviderHarness.Server(token: null)));
        Assert.Null(SolusEndpoint.TryCreate(ProviderHarness.Server(token: "a b")));
        Assert.Null(SolusEndpoint.TryCreate(ProviderHarness.Server(token: "a\r\nX-Evil: 1")));
        Assert.Null(SolusEndpoint.TryCreate(ProviderHarness.Server(host: "panel.example.test/evil")));
        Assert.Null(SolusEndpoint.TryCreate(ProviderHarness.Server(host: "user@panel.example.test")));
    }

    /// <summary>
    /// The description of an endpoint never holds the token, and the token travels only as a bearer header.
    /// </summary>
    [Fact]
    public void Endpoint_KeepsTheTokenInTheHeaderOnly()
    {
        var endpoint = SolusEndpoint.TryCreate(ProviderHarness.Server());

        Assert.NotNull(endpoint);
        Assert.DoesNotContain(FakeSolus.Token, endpoint.ToString(), StringComparison.Ordinal);
        Assert.Equal("Bearer", endpoint.Authorization().Scheme);
        Assert.Equal(FakeSolus.Token, endpoint.Authorization().Parameter);
    }
}
