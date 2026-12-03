using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.SolusVm.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Application;

/// <summary>
/// What every operation on an existing server shares: reading the server the host's reference names, turning a failure
/// into an outcome, and refusing to act on a server that is in the middle of a task.
/// </summary>
internal static class SolusServerAccess
{
    /// <summary>
    /// Reads the server a service refers to.
    /// </summary>
    /// <param name="api">The client of the panel.</param>
    /// <param name="service">The service; its reference is the panel's id of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server, or <c>NotFound</c> when the reference is not an id or the panel holds no such server.</returns>
    public static Task<SolusResult<SolusServer>> LoadAsync(ISolusApi api, PanelService service, CancellationToken ct)
    {
        return SolusIds.TryParse(service.ProvisioningRef, out var id)
            ? api.GetServerAsync(id, ct)
            : Task.FromResult(SolusResult<SolusServer>.Fail(SolusFailure.NotFound));
    }

    /// <summary>
    /// Turns a failure into the answer of an operation that returns no value.
    /// </summary>
    /// <param name="failure">The failure.</param>
    /// <returns><c>NotFound</c>, <c>Pending</c> for an unfinished change, otherwise a refusal.</returns>
    public static PanelActionResult ActionFor(SolusFailure failure)
    {
        return failure switch
        {
            SolusFailure.NotFound => PanelActionResult.NotFound(),
            SolusFailure.Unfinished => PanelActionResult.Pending(),
            _ => PanelActionResult.Refused(SolusErrors.ToRefusal(failure)),
        };
    }

    /// <summary>
    /// Turns the result of a call that returns no value into the answer of an operation.
    /// </summary>
    /// <param name="result">The result of the call.</param>
    /// <param name="onSuccess">The answer when the call succeeded.</param>
    /// <returns><paramref name="onSuccess"/>, or the answer for the failure.</returns>
    public static PanelActionResult ActionFor(SolusResult result, PanelActionResult onSuccess)
    {
        return result.Failure is { } failure ? ActionFor(failure) : onSuccess;
    }

    /// <summary>
    /// Turns a failure into the answer of an operation that returns a value.
    /// </summary>
    /// <typeparam name="T">The kind of value.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <returns><c>NotFound</c> for a missing server, otherwise a refusal.</returns>
    public static ValueResult<T, PanelRefusalReason> ValueFor<T>(SolusFailure failure)
        where T : class
    {
        return failure == SolusFailure.NotFound
            ? ValueResult<T, PanelRefusalReason>.NotFound()
            : ValueResult<T, PanelRefusalReason>.Refused(SolusErrors.ToRefusal(failure));
    }

    /// <summary>
    /// Makes sure a server is in no task and in a known power state, the only condition an operation can act on.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <exception cref="SolusApiException">The server is processing a task or its state is unknown; the host retries.</exception>
    public static void RequireSettled(SolusServer server)
    {
        if (!server.IsSettled)
        {
            throw new SolusApiException(
                SolusApiFailureKind.Unsettled,
                "the server is processing a task or its state is unknown");
        }
    }
}
