using Innovayse.Hostpanel.Plugins.SolusVm.Domain;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;

/// <summary>
/// The paths of the SolusVM 2 API below its prefix, and the names of the server actions, as the API documentation
/// (<c>admin-docs.json</c>, server <c>/api/v1/</c>) lists them.
/// </summary>
public static class SolusPaths
{
    /// <summary>
    /// The prefix every path starts with.
    /// </summary>
    public const string Prefix = "api/v1";

    /// <summary>
    /// The collection of servers.
    /// </summary>
    public const string Servers = "servers";

    /// <summary>
    /// The collection of plans.
    /// </summary>
    public const string Plans = "plans";

    /// <summary>
    /// The collection of OS images.
    /// </summary>
    public const string OsImages = "os_images";

    /// <summary>
    /// The collection of locations.
    /// </summary>
    public const string Locations = "locations";

    /// <summary>
    /// The action that starts a server.
    /// </summary>
    public const string Start = "start";

    /// <summary>
    /// The action that stops a server.
    /// </summary>
    public const string Stop = "stop";

    /// <summary>
    /// The action that restarts a server.
    /// </summary>
    public const string Restart = "restart";

    /// <summary>
    /// The action that moves a server to another plan.
    /// </summary>
    public const string Resize = "resize";

    /// <summary>
    /// The action that reinstalls a server.
    /// </summary>
    public const string Reinstall = "reinstall";

    /// <summary>
    /// The action that resets the root password of a server.
    /// </summary>
    public const string ResetPassword = "reset_password";

    /// <summary>
    /// Builds the path of one server.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <returns>The path.</returns>
    public static string Server(int id)
    {
        return $"{Servers}/{SolusIds.Format(id)}";
    }

    /// <summary>
    /// Builds the path of an action on one server.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="action">The name of the action, one of the constants of this class.</param>
    /// <returns>The path.</returns>
    public static string ServerAction(int id, string action)
    {
        return $"{Server(id)}/{action}";
    }
}
