namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

/// <summary>
/// One server the fake panel holds, with the members the fake writes into a server resource. Synthetic values only.
/// </summary>
internal sealed class FakeServer
{
    /// <summary>
    /// Gets or sets the panel's id of the server.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the host name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description, where the plugin writes its service marker.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the status word, one of the documented words.
    /// </summary>
    public string Status { get; set; } = "started";

    /// <summary>
    /// Gets or sets whether a task is running on the server.
    /// </summary>
    public bool IsProcessing { get; set; }

    /// <summary>
    /// Gets or sets the id of the plan.
    /// </summary>
    public int PlanId { get; set; } = FakeSolus.SmallPlanId;

    /// <summary>
    /// Gets or sets the id of the OS image version installed.
    /// </summary>
    public int OsVersionId { get; set; } = FakeSolus.UbuntuVersionId;

    /// <summary>
    /// Gets or sets the primary IPv4 address; documentation range only.
    /// </summary>
    public string Ipv4 { get; set; } = "192.0.2.10";

    /// <summary>
    /// Gets or sets the primary IPv6 address; documentation range only.
    /// </summary>
    public string Ipv6 { get; set; } = "2001:db8::10";

    /// <summary>
    /// Gets or sets the root password the server has. Secret in the tests' sense: it must never reach a log.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the user data sent with the create or the last reinstall.
    /// </summary>
    public string? UserData { get; set; }
}
