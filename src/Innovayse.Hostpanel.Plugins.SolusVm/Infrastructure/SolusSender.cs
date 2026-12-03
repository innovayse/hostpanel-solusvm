using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure;

/// <summary>
/// Sends one call on the client the host's transport provides and reads its answer within the limits of
/// <see cref="SolusLimits"/>, which <see cref="PluginHttp"/> keeps. A success is the JSON the caller asked for. An error
/// answer is decided from its HTTP status and from whether its body is a JSON object (<see cref="SolusErrors.Classify"/>);
/// a clear, final refusal comes back as a failure, everything else is thrown as a <see cref="SolusApiException"/> that
/// has a kind and no inner exception. It logs the label of the call and the HTTP status, and nothing the panel said.
/// </summary>
internal sealed class SolusSender
{
    /// <summary>
    /// The media type the plugin asks the panel to answer in and sends.
    /// </summary>
    private const string JsonMediaType = "application/json";

    /// <summary>
    /// The client from the host's transport; the host owns its connection pool and its certificate checks.
    /// </summary>
    private readonly HttpClient _client;

    /// <summary>
    /// Sends a request under a deadline and reads a body up to a limit.
    /// </summary>
    private readonly PluginHttp _http;

    /// <summary>
    /// Where the panel answers and the token the requests are signed with.
    /// </summary>
    private readonly SolusEndpoint _endpoint;

    /// <summary>
    /// Structured logger; it never receives the token, a name or the panel's text.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// How much of an answer is read and for how long.
    /// </summary>
    private readonly SolusLimits _limits;

    /// <summary>
    /// Initializes the sender.
    /// </summary>
    /// <param name="http">The client created by the host's transport for this operation.</param>
    /// <param name="endpoint">Where the panel answers and the token to sign with.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read and for how long.</param>
    /// <param name="time">The clock the deadline of a call is measured on.</param>
    public SolusSender(HttpClient http, SolusEndpoint endpoint, ILogger logger, SolusLimits limits, TimeProvider time)
    {
        _client = http;
        _http = new PluginHttp(time);
        _endpoint = endpoint;
        _logger = logger;
        _limits = limits;
    }

    /// <summary>
    /// Sends a call whose answer carries nothing the caller needs.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a clear, final refusal.</returns>
    /// <exception cref="SolusApiException">The panel answered something that leaves the outcome unknown.</exception>
    public async Task<SolusResult> SendAsync(SolusCall call, CancellationToken ct)
    {
        var exchange = await ExchangeAsync(call, ct);
        return exchange.Failure is { } failure ? SolusResult.Fail(failure) : SolusResult.Accept();
    }

    /// <summary>
    /// Sends a call and reads the JSON it answers.
    /// </summary>
    /// <typeparam name="TWire">The shape of the answer.</typeparam>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer, or a clear, final refusal.</returns>
    /// <exception cref="SolusApiException">The panel answered something that leaves the outcome unknown.</exception>
    public async Task<SolusResult<TWire>> SendAsync<TWire>(SolusCall call, CancellationToken ct)
        where TWire : class
    {
        var exchange = await ExchangeAsync(call, ct);
        return exchange.Failure is { } failure
            ? SolusResult<TWire>.Fail(failure)
            : SolusResult<TWire>.Accept(Read<TWire>(call, exchange.Value));
    }

    /// <summary>
    /// Tells whether the body of an error answer is a JSON object, which is what tells the panel's own answer from that
    /// of a proxy. Nothing of the body is kept.
    /// </summary>
    /// <param name="text">The body, which may be anything.</param>
    /// <returns><see langword="true"/> for a JSON object.</returns>
    private static bool IsJsonObject(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            return document.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Reads the JSON of a successful answer.
    /// </summary>
    /// <typeparam name="TWire">The shape of the answer.</typeparam>
    /// <param name="call">The call it answers.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The deserialized answer.</returns>
    /// <exception cref="SolusApiException">The body is not the expected JSON.</exception>
    private static TWire Read<TWire>(SolusCall call, SolusReply reply)
        where TWire : class
    {
        try
        {
            return JsonSerializer.Deserialize<TWire>(reply.Text, SolusJson.Options)
                ?? throw new SolusApiException(
                    SolusApiFailureKind.Unexpected,
                    call.Operation,
                    reply.Status,
                    "the answer is empty");
        }
        catch (JsonException)
        {
            throw new SolusApiException(
                SolusApiFailureKind.Unexpected,
                call.Operation,
                reply.Status,
                "the answer is not the expected JSON");
        }
    }

    /// <summary>
    /// Turns a fault of the HTTP helper into the plugin's own exception. This is the one place the faults are mapped.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/> when no answer had arrived.</param>
    /// <param name="exception">The fault; it holds no address, and nothing of it is logged.</param>
    /// <returns>The exception to throw.</returns>
    /// <exception cref="InvalidOperationException">The fault is one the SDK did not have when this was written.</exception>
    private static SolusApiException Translate(SolusCall call, HttpStatusCode? status, PluginHttpException exception)
    {
        return exception.Fault switch
        {
            PluginHttpFault.TooLarge => Unexpected(call, status, "the answer is larger than the plugin reads"),
            PluginHttpFault.UnexpectedHost => Unexpected(call, status, "the answer did not come from the panel's address"),
            PluginHttpFault.TimedOut => new SolusApiException(
                SolusApiFailureKind.TimedOut,
                call.Operation,
                "the panel did not answer within the deadline"),
            PluginHttpFault.Transport => new SolusApiException(
                SolusApiFailureKind.Unreachable,
                call.Operation,
                "the panel could not be reached"),
            _ => throw new InvalidOperationException("Unknown HTTP fault."),
        };
    }

    /// <summary>
    /// Builds the exception for a fault that concerns an answer, naming its HTTP status when there is one.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/>.</param>
    /// <param name="problem">The short problem.</param>
    /// <returns>The exception.</returns>
    private static SolusApiException Unexpected(SolusCall call, HttpStatusCode? status, string problem)
    {
        return status is { } code
            ? new SolusApiException(SolusApiFailureKind.Unexpected, call.Operation, code, problem)
            : new SolusApiException(SolusApiFailureKind.Unexpected, call.Operation, problem);
    }

    /// <summary>
    /// Makes sure an answer is not a redirect and came from the panel's own address. The token must never follow a
    /// redirect to another place, and a redirect that was not followed leaves the outcome unknown.
    /// </summary>
    /// <param name="call">The call it answers.</param>
    /// <param name="response">The answer, whose headers have been read.</param>
    /// <exception cref="SolusApiException">The answer is a redirect.</exception>
    /// <exception cref="PluginHttpException">The answer came from another address.</exception>
    private void RequirePanelAnswer(SolusCall call, HttpResponseMessage response)
    {
        if (response.StatusCode is >= HttpStatusCode.MultipleChoices and < HttpStatusCode.BadRequest)
        {
            throw new SolusApiException(
                SolusApiFailureKind.Unexpected,
                call.Operation,
                response.StatusCode,
                "the panel answered with a redirect");
        }

        PluginHttp.EnsureFinalHost(response, _endpoint.BaseAddress);
    }

    /// <summary>
    /// Sends a call and reads the whole answer within the limits.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer of a success, or a clear, final refusal.</returns>
    /// <exception cref="SolusApiException">The outcome is unknown.</exception>
    private async Task<SolusResult<SolusReply>> ExchangeAsync(SolusCall call, CancellationToken ct)
    {
        using var message = BuildMessage(call);
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(_client, message, _limits.Deadline, ct);
        }
        catch (PluginHttpException exception)
        {
            throw Translate(call, null, exception);
        }

        using (response)
        {
            try
            {
                RequirePanelAnswer(call, response);
                var bytes = await _http.ReadBoundedAsync(response, _limits.MaxBodyBytes, _limits.Deadline, ct);
                return Classify(call, response, Encoding.UTF8.GetString(bytes));
            }
            catch (PluginHttpException exception)
            {
                throw Translate(call, response.StatusCode, exception);
            }
        }
    }

    /// <summary>
    /// Classifies an answer that came from the panel: a success, a clear and final refusal, or an unknown outcome.
    /// </summary>
    /// <param name="call">The call it answers.</param>
    /// <param name="response">The answer, whose headers have been read.</param>
    /// <param name="text">The body.</param>
    /// <returns>The answer of a success, or a clear, final refusal.</returns>
    /// <exception cref="SolusApiException">The answer is not a clear refusal.</exception>
    private SolusResult<SolusReply> Classify(SolusCall call, HttpResponseMessage response, string text)
    {
        if (response.IsSuccessStatusCode)
        {
            return SolusResult<SolusReply>.Accept(new SolusReply(response.StatusCode, text));
        }

        if (SolusErrors.Classify(response.StatusCode, IsJsonObject(text)) is { } failure)
        {
            _logger.LogWarning(
                "SolusVM {Operation} was refused (HTTP {Status}).",
                call.Operation,
                (int)response.StatusCode);
            return SolusResult<SolusReply>.Fail(failure);
        }

        throw new SolusApiException(
            SolusErrors.KindOf(response.StatusCode),
            call.Operation,
            response.StatusCode,
            "unexpected answer");
    }

    /// <summary>
    /// Builds the request of a call, signed with the token.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <returns>The request.</returns>
    private HttpRequestMessage BuildMessage(SolusCall call)
    {
        var message = new HttpRequestMessage(call.Method, _endpoint.Resolve(call.Path, call.Query));
        message.Headers.Authorization = _endpoint.Authorization();
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));
        if (call.Body is { } body)
        {
            message.Content = new StringContent(body, Encoding.UTF8, JsonMediaType);
        }

        return message;
    }
}
