using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// How SolusVM 2 answered a call that returns nothing: it did it, or it gave a clear, final refusal.
/// </summary>
/// <param name="Failure">Why the panel refused, or <see langword="null"/> when the call succeeded.</param>
public sealed record SolusResult(SolusFailure? Failure)
{
    /// <summary>
    /// Builds the answer for a call that succeeded.
    /// </summary>
    /// <returns>A result without a failure.</returns>
    public static SolusResult Accept()
    {
        return new SolusResult((SolusFailure?)null);
    }

    /// <summary>
    /// Builds the answer for a refused call.
    /// </summary>
    /// <param name="failure">Why the panel refused.</param>
    /// <returns>A result carrying the failure.</returns>
    public static SolusResult Fail(SolusFailure failure)
    {
        return new SolusResult(failure);
    }
}
