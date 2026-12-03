using System.Net.Http.Headers;
using Hostpanel.Sdk.Plugins.Provisioning;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;

/// <summary>
/// Where the operator's SolusVM 2 panel answers and the API token the plugin signs its requests with. The address is the
/// host name and port of the saved server record, always over HTTPS: a record saved without SSL gets no endpoint, so the
/// token never travels in clear text, and the certificate is checked by the host's transport as for any HTTPS call (the
/// plugin never turns that check off). The token goes only in the authorization header, never in an address, and never
/// appears in <see cref="ToString"/>.
/// </summary>
public sealed class SolusEndpoint
{
    /// <summary>
    /// The scheme of the authorization header, as the API documentation names it.
    /// </summary>
    private const string BearerScheme = "Bearer";

    /// <summary>
    /// The port of a record that names none: the standard HTTPS port, which the API documentation uses.
    /// </summary>
    private const int DefaultPort = 443;

    /// <summary>
    /// The highest TCP port.
    /// </summary>
    private const int MaxPort = 65535;

    /// <summary>
    /// The separator between two query arguments.
    /// </summary>
    private const string ArgumentSeparator = "&";

    /// <summary>
    /// The separator between the name and the value of a query argument.
    /// </summary>
    private const string ValueSeparator = "=";

    /// <summary>
    /// The API token, kept private so only the header builder can read it.
    /// </summary>
    private readonly string _token;

    /// <summary>
    /// Initializes the endpoint.
    /// </summary>
    /// <param name="baseAddress">The root of the panel: scheme, host and port.</param>
    /// <param name="token">The API token.</param>
    private SolusEndpoint(Uri baseAddress, string token)
    {
        BaseAddress = baseAddress;
        _token = token;
    }

    /// <summary>
    /// Gets the root of the panel: HTTPS, the host and the port, no path.
    /// </summary>
    public Uri BaseAddress { get; }

    /// <summary>
    /// Builds the endpoint of a server the host saved.
    /// </summary>
    /// <param name="server">The server: host name, optional port, the SSL setting and the API token.</param>
    /// <returns>
    /// The endpoint, or <see langword="null"/> when there is no token, the token holds a space or a control character,
    /// the server is not saved with SSL, the host name is not a plain DNS name or IP address, or the port is out of range.
    /// </returns>
    public static SolusEndpoint? TryCreate(PanelServerConnection server)
    {
        if (!server.UseSsl || string.IsNullOrWhiteSpace(server.ApiToken) || server.ApiToken.Any(IsUnsafeInHeader))
        {
            return null;
        }

        var host = server.Hostname?.Trim();
        if (string.IsNullOrEmpty(host) || Uri.CheckHostName(host) == UriHostNameType.Unknown)
        {
            return null;
        }

        var port = server.Port ?? DefaultPort;
        if (port is < 1 or > MaxPort)
        {
            return null;
        }

        return new SolusEndpoint(new UriBuilder(Uri.UriSchemeHttps, host, port).Uri, server.ApiToken);
    }

    /// <summary>
    /// Builds the address of a call.
    /// </summary>
    /// <param name="path">The path below the API prefix, such as <c>servers/42</c>.</param>
    /// <param name="query">The query arguments, every name and value in clear text.</param>
    /// <returns>The absolute address with the arguments escaped.</returns>
    public Uri Resolve(string path, IEnumerable<KeyValuePair<string, string>> query)
    {
        var text = string.Join(
            ArgumentSeparator,
            query.Select(pair => Uri.EscapeDataString(pair.Key) + ValueSeparator + Uri.EscapeDataString(pair.Value)));
        return new UriBuilder(BaseAddress) { Path = $"/{SolusPaths.Prefix}/{path}", Query = text }.Uri;
    }

    /// <summary>
    /// Builds the authorization header of a request.
    /// </summary>
    /// <returns>The bearer header; its value is a secret.</returns>
    public AuthenticationHeaderValue Authorization()
    {
        return new AuthenticationHeaderValue(BearerScheme, _token);
    }

    /// <summary>
    /// Describes the endpoint without its token, so a log line or a failed assertion cannot leak it.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"SolusEndpoint {{ BaseAddress = {BaseAddress}, Token = *** }}";
    }

    /// <summary>
    /// Tells whether a character of a token would break a header: a space or a control character.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a space or a control character.</returns>
    private static bool IsUnsafeInHeader(char character)
    {
        return char.IsWhiteSpace(character) || char.IsControl(character);
    }
}
