using System.Net;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;

/// <summary>
/// An answer or a state of SolusVM 2 that leaves the outcome of an operation unknown. The host treats the operation as
/// unfinished and retries it. The message names the operation, the HTTP status and a short problem, and nothing else:
/// no response body, no address, no token and no name. It never carries an inner exception, because the message of a
/// transport fault holds the host and the port.
/// </summary>
public sealed class SolusApiException : Exception
{
    /// <summary>
    /// Initializes the exception for a problem that has no single call or HTTP status.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="problem">What was wrong, in words that carry no panel text and no caller value.</param>
    public SolusApiException(SolusApiFailureKind kind, string problem)
        : base($"SolusVM: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Initializes the exception for a problem with one call that has no HTTP status.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call, for example <c>get server</c>.</param>
    /// <param name="problem">What was wrong, in words that carry no panel text and no caller value.</param>
    public SolusApiException(SolusApiFailureKind kind, string operation, string problem)
        : base($"SolusVM {operation}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Initializes the exception for an answer of the panel.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call.</param>
    /// <param name="httpStatus">The HTTP status the panel answered.</param>
    /// <param name="problem">What was wrong, in words that carry no panel text and no caller value.</param>
    public SolusApiException(SolusApiFailureKind kind, string operation, HttpStatusCode httpStatus, string problem)
        : base($"SolusVM {operation} failed with HTTP {(int)httpStatus}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Gets why the outcome is unknown.
    /// </summary>
    public SolusApiFailureKind Kind { get; }
}
