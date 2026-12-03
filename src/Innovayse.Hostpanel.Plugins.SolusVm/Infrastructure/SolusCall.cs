using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure;

/// <summary>
/// One call to the API, described before it is sent.
/// </summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Operation">
/// The label of the call, one of <c>SolusOperations</c>, used in log lines and exception messages.
/// </param>
/// <param name="Path">The path below the API prefix.</param>
/// <param name="Query">The query arguments in clear text.</param>
/// <param name="Body">The JSON text sent as the body, or <see langword="null"/> for none.</param>
internal sealed record SolusCall(
    HttpMethod Method,
    string Operation,
    string Path,
    IReadOnlyList<KeyValuePair<string, string>> Query,
    string? Body)
{
    /// <summary>
    /// Describes a read.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the API prefix.</param>
    /// <param name="query">The query arguments.</param>
    /// <returns>The call.</returns>
    public static SolusCall Get(string operation, string path, IReadOnlyList<KeyValuePair<string, string>> query)
    {
        return new SolusCall(HttpMethod.Get, operation, path, query, null);
    }

    /// <summary>
    /// Describes a call that starts something and sends no body.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the API prefix.</param>
    /// <returns>The call.</returns>
    public static SolusCall Post(string operation, string path)
    {
        return new SolusCall(HttpMethod.Post, operation, path, [], null);
    }

    /// <summary>
    /// Describes a call that starts something and sends a body.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the API prefix.</param>
    /// <param name="body">The body.</param>
    /// <returns>The call.</returns>
    public static SolusCall Post<TBody>(string operation, string path, TBody body)
        where TBody : class
    {
        return new SolusCall(HttpMethod.Post, operation, path, [], Serialize(body));
    }

    /// <summary>
    /// Describes a call that deletes something.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the API prefix.</param>
    /// <returns>The call.</returns>
    public static SolusCall Delete(string operation, string path)
    {
        return new SolusCall(HttpMethod.Delete, operation, path, [], null);
    }

    /// <summary>
    /// Writes a body as the JSON text the panel reads, by the type the caller names.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="body">The body.</param>
    /// <returns>The JSON text.</returns>
    private static string Serialize<TBody>(TBody body)
        where TBody : class
    {
        return JsonSerializer.Serialize(body, SolusJson.Options);
    }
}
