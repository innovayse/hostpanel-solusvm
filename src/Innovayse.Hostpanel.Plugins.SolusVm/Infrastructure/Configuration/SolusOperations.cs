namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;

/// <summary>
/// The labels of the calls the plugin makes, used in log lines and exception messages instead of an address, so no
/// server id or name appears in either.
/// </summary>
public static class SolusOperations
{
    /// <summary>
    /// Reads one server.
    /// </summary>
    public const string GetServer = "get server";

    /// <summary>
    /// Reads a page of servers.
    /// </summary>
    public const string ListServers = "list servers";

    /// <summary>
    /// Searches the servers by name.
    /// </summary>
    public const string FindServers = "find servers";

    /// <summary>
    /// Reads the plans.
    /// </summary>
    public const string ListPlans = "list plans";

    /// <summary>
    /// Reads the OS images.
    /// </summary>
    public const string ListImages = "list os images";

    /// <summary>
    /// Reads the locations.
    /// </summary>
    public const string ListLocations = "list locations";

    /// <summary>
    /// Creates a server.
    /// </summary>
    public const string CreateServer = "create server";

    /// <summary>
    /// Deletes a server.
    /// </summary>
    public const string DeleteServer = "delete server";

    /// <summary>
    /// Starts a server.
    /// </summary>
    public const string Start = "start";

    /// <summary>
    /// Stops a server.
    /// </summary>
    public const string Stop = "stop";

    /// <summary>
    /// Restarts a server.
    /// </summary>
    public const string Restart = "restart";

    /// <summary>
    /// Moves a server to another plan.
    /// </summary>
    public const string Resize = "resize";

    /// <summary>
    /// Reinstalls a server.
    /// </summary>
    public const string Reinstall = "reinstall";

    /// <summary>
    /// Resets the root password of a server.
    /// </summary>
    public const string ResetPassword = "reset password";
}
