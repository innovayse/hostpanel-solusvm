using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// Decides what an error answer of SolusVM 2 means. The API documentation lists the HTTP statuses of each call but
/// documents no error body, so the decision uses the HTTP status and whether the body is a JSON object, never any text
/// of the body: the text can echo what the caller sent, and the plugin never reads it. A body that is not a JSON object
/// is the answer of a proxy or a web server in front of the panel, and is never taken for the panel's refusal.
/// </summary>
public static class SolusErrors
{
    /// <summary>
    /// Decides whether an error answer is one of the clear, final refusals.
    /// </summary>
    /// <param name="httpStatus">The HTTP status of the answer.</param>
    /// <param name="isJsonObject">Whether the body is a JSON object.</param>
    /// <returns>The failure, or <see langword="null"/> when the caller must throw.</returns>
    public static SolusFailure? Classify(HttpStatusCode httpStatus, bool isJsonObject)
    {
        if (!isJsonObject)
        {
            return null;
        }

        return httpStatus switch
        {
            HttpStatusCode.NotFound => SolusFailure.NotFound,
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => SolusFailure.AccessDenied,
            HttpStatusCode.UnprocessableEntity => SolusFailure.Rejected,
            _ => null,
        };
    }

    /// <summary>
    /// Turns a failure into the reason the host shows.
    /// </summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The refusal reason.</returns>
    /// <exception cref="SolusApiException">
    /// <paramref name="failure"/> is <see cref="SolusFailure.NotFound"/> or <see cref="SolusFailure.Unfinished"/>, each an
    /// outcome of its own where it is expected and an answer the plugin cannot act on anywhere else.
    /// </exception>
    public static PanelRefusalReason ToRefusal(SolusFailure failure)
    {
        return failure switch
        {
            SolusFailure.AccessDenied => PanelRefusalReason.AccessDenied,
            SolusFailure.Rejected => PanelRefusalReason.Other,
            _ => throw new SolusApiException(
                SolusApiFailureKind.Unexpected,
                "the panel answered something that is no refusal where a refusal was expected"),
        };
    }

    /// <summary>
    /// Decides why an error answer that is not a clear refusal leaves the outcome unknown.
    /// </summary>
    /// <param name="httpStatus">The HTTP status of the answer.</param>
    /// <returns>The kind of the exception to throw.</returns>
    public static SolusApiFailureKind KindOf(HttpStatusCode httpStatus)
    {
        return httpStatus switch
        {
            HttpStatusCode.TooManyRequests => SolusApiFailureKind.RateLimited,
            >= HttpStatusCode.InternalServerError => SolusApiFailureKind.ServerError,
            _ => SolusApiFailureKind.Unexpected,
        };
    }
}
