using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// The marker that records which service a server was created for. It is written into the server's
/// <c>description</c> in the same request that creates the server, so a server can never exist without it, and it is
/// read back to tell the earlier attempt of the same service from a stranger's server with the same name. SolusVM 2 also
/// has tags, but a tag is set by a second call after the create, so a lost answer between the two would leave an
/// untagged server that a retry could not recognise.
/// </summary>
public static class SolusServiceMarker
{
    /// <summary>
    /// The text the marker starts with.
    /// </summary>
    public const string Prefix = "hostpanel-service-";

    /// <summary>
    /// Writes the marker of a service.
    /// </summary>
    /// <param name="serviceId">The host's id of the service.</param>
    /// <returns>The description to create the server with.</returns>
    public static string For(int serviceId)
    {
        return Prefix + serviceId.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Tells whether a description is exactly the marker of a service.
    /// </summary>
    /// <param name="description">The description of a server, or <see langword="null"/>.</param>
    /// <param name="serviceId">The host's id of the service.</param>
    /// <returns><see langword="true"/> when the server was created by this plugin for that service.</returns>
    public static bool IsOwnedBy(string? description, int serviceId)
    {
        return string.Equals(description, For(serviceId), StringComparison.Ordinal);
    }
}
