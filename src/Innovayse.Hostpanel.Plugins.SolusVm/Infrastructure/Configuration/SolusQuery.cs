namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;

/// <summary>
/// The names of the query arguments the plugin sends.
/// </summary>
public static class SolusQuery
{
    /// <summary>
    /// The number of the page wanted, 1 for the first.
    /// </summary>
    public const string Page = "page";

    /// <summary>
    /// The free text search of the server list. Its matching is not documented, so the plugin keeps exact names only.
    /// </summary>
    public const string Search = "filter[search]";
}
