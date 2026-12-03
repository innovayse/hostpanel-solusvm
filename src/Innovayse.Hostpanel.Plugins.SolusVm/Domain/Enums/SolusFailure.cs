namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

/// <summary>
/// The final answers of the SolusVM 2 API, and the one unfinished change, that the plugin turns into an outcome instead
/// of an exception. Every other answer (a rate limit, a server error, any other client error, an answer that is not
/// the panel's JSON) leaves the result unknown and is thrown. The values start at 1 and are never renumbered.
/// </summary>
public enum SolusFailure
{
    /// <summary>
    /// The panel holds no such resource: HTTP 404 with a JSON object body.
    /// </summary>
    NotFound = 1,

    /// <summary>
    /// The API token is invalid or may not do this: HTTP 401 or 403 with a JSON object body.
    /// </summary>
    AccessDenied = 2,

    /// <summary>
    /// The panel refused the request as invalid: HTTP 422 with a JSON object body. The documentation names no code that
    /// tells a quota or capacity refusal from any other validation error, so this is one final refusal for all of them.
    /// </summary>
    Rejected = 3,

    /// <summary>
    /// The panel accepted a power change, a plan change or a delete and had not shown it when the bounded wait ended.
    /// The host repeats the call, which reads the state the panel has reached by then.
    /// </summary>
    Unfinished = 4,
}
