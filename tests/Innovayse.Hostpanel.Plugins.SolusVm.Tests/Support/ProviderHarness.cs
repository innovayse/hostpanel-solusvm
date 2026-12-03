using System.Globalization;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Store;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Application;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

/// <summary>
/// The provider wired the way the host wires it, with the real classes and only the outside faked: a fake panel behind a
/// fake transport, a recording logger, an in-memory plugin store and a clock whose pauses take no time. It is the one
/// place a provider is built in the tests, and it also builds the contexts the tests send.
/// </summary>
internal sealed class ProviderHarness
{
    /// <summary>
    /// The root password every sample create asks for; synthetic.
    /// </summary>
    public const string SamplePassword = "Sample-pass-9154";

    /// <summary>
    /// The host name of the saved panel; a reserved test name.
    /// </summary>
    public const string Host = "panel.example.test";

    /// <summary>
    /// The service id every sample uses.
    /// </summary>
    public const int ServiceId = 42;

    /// <summary>
    /// The moment the clock starts at.
    /// </summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 30, 0, TimeSpan.Zero);

    /// <summary>
    /// Initializes the harness with an empty panel and the location setting.
    /// </summary>
    /// <param name="location">The location setting, or <see langword="null"/> to leave it out.</param>
    public ProviderHarness(string? location = "3")
    {
        Panel = new FakeSolus();
        Transport = new FakePanelTransport(Panel);
        Log = new RecordingLogger<SolusProvisioningProvider>();
        Clock = new SteppingClock(Now);
        Store = new InMemoryPluginStore();
        var settings = new Dictionary<string, string?>();
        if (location is not null)
        {
            settings["integration:solusvm:location"] = location;
        }

        Provider = new SolusProvisioningProvider(
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
            Log,
            Transport,
            Store,
            Clock);
    }

    /// <summary>
    /// Gets the fake panel.
    /// </summary>
    public FakeSolus Panel { get; }

    /// <summary>
    /// Gets the fake transport.
    /// </summary>
    public FakePanelTransport Transport { get; }

    /// <summary>
    /// Gets the logger the provider writes to.
    /// </summary>
    public RecordingLogger<SolusProvisioningProvider> Log { get; }

    /// <summary>
    /// Gets the plugin store the provider keeps its marks in.
    /// </summary>
    public InMemoryPluginStore Store { get; }

    /// <summary>
    /// Gets the clock, which counts the pauses and shows how long the plugin waited.
    /// </summary>
    public SteppingClock Clock { get; }

    /// <summary>
    /// Gets the provider under test.
    /// </summary>
    public SolusProvisioningProvider Provider { get; }

    /// <summary>
    /// Builds the saved panel, reached over HTTPS on the default port.
    /// </summary>
    /// <param name="token">The token to use; the fake accepts <see cref="FakeSolus.Token"/>.</param>
    /// <param name="useSsl">The server's SSL setting.</param>
    /// <param name="host">The host name.</param>
    /// <returns>The server.</returns>
    public static PanelServerConnection Server(string? token = FakeSolus.Token, bool useSsl = true, string host = Host)
    {
        return new PanelServerConnection(7, "panel-one", host, null, null, useSsl, null, null, token);
    }

    /// <summary>
    /// Builds the service of a reference.
    /// </summary>
    /// <param name="reference">The server's reference, or <see langword="null"/> for a create.</param>
    /// <returns>The service.</returns>
    public static PanelService Service(string? reference)
    {
        return new PanelService(ServiceId, reference);
    }

    /// <summary>
    /// Writes the reference of a server as the host keeps it.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns>The reference.</returns>
    public static string Reference(FakeServer server)
    {
        return server.Id.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Builds the context of an operation on one server.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns>The context.</returns>
    public static PanelAccountContext On(FakeServer server)
    {
        return new PanelAccountContext(Server(), Service(Reference(server)));
    }

    /// <summary>
    /// Builds the context of an operation on a reference the panel does not hold.
    /// </summary>
    /// <returns>The context.</returns>
    public static PanelAccountContext OnUnknown()
    {
        return new PanelAccountContext(Server(), Service("99999"));
    }

    /// <summary>
    /// Builds a create for the sample client.
    /// </summary>
    /// <param name="name">The server name the host chose.</param>
    /// <param name="plan">The plan id as text.</param>
    /// <param name="image">The OS image version id as text.</param>
    /// <param name="sshKey">An SSH public key, or <see langword="null"/> for none.</param>
    /// <returns>The context.</returns>
    public static VirtualServerCreateContext Create(
        string name = "web-0142",
        string plan = "11",
        string image = "152",
        string? sshKey = null)
    {
        return new VirtualServerCreateContext(
            Server(),
            Service(null),
            new PanelClientRef("client-1", "owner@example.test", "Sample Client"),
            new PanelPackage(plan),
            image,
            name,
            SamplePassword,
            sshKey);
    }

    /// <summary>
    /// Tells whether the provider has a mark set on a server, by reading the store the way the provider does.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="mark">The mark.</param>
    /// <returns><see langword="true"/> when the mark is set.</returns>
    public async Task<bool> IsMarkedAsync(FakeServer server, SolusMark mark)
    {
        return await Store.GetAsync(SolusMarkKeys.For(server.Id, mark), CancellationToken.None) is not null;
    }

    /// <summary>
    /// Sets a mark on a server, as if the provider had set it earlier.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="mark">The mark.</param>
    /// <returns>A task that completes when the mark is in the store.</returns>
    public Task MarkAsync(FakeServer server, SolusMark mark)
    {
        return Store.SetAsync(SolusMarkKeys.For(server.Id, mark), SolusMarkKeys.SetValue, CancellationToken.None);
    }

    /// <summary>
    /// Tells whether any log line holds a secret.
    /// </summary>
    /// <param name="secrets">The secrets.</param>
    /// <returns><see langword="true"/> when one of them appears in a line.</returns>
    public bool LogHoldsAny(params string[] secrets)
    {
        return Log.Lines.Any(line => secrets.Any(secret => line.Contains(secret, StringComparison.Ordinal)));
    }
}
