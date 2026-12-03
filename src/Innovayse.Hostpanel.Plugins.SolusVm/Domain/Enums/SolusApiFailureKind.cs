namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

/// <summary>
/// Why an operation on SolusVM 2 ended with an unknown outcome and was thrown as a
/// <see cref="Exceptions.SolusApiException"/>. A caller decides from the kind, never from the message. The values start
/// at 1 and are never renumbered.
/// </summary>
public enum SolusApiFailureKind
{
    /// <summary>
    /// An answer the plugin cannot act on: a client error that is not a clear refusal, a redirect, a body that is not the
    /// panel's JSON or is too large, or an answer from another host.
    /// </summary>
    Unexpected = 1,

    /// <summary>
    /// The panel answered HTTP 429.
    /// </summary>
    RateLimited = 2,

    /// <summary>
    /// The panel answered HTTP 500 or above.
    /// </summary>
    ServerError = 3,

    /// <summary>
    /// The panel could not be reached or the connection broke before the answer was complete.
    /// </summary>
    Unreachable = 4,

    /// <summary>
    /// The panel did not answer within the deadline of one call.
    /// </summary>
    TimedOut = 5,

    /// <summary>
    /// A server is in the middle of another task, or a change did not show within the time the plugin waits.
    /// </summary>
    Unsettled = 6,
}
