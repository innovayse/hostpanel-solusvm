using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure;

/// <summary>
/// Waits for a server to reach a state, reading it every <see cref="SolusPolling.Interval"/> until the state shows or the
/// time is up. The time is measured on the injected clock, reads included, so a slow panel cannot stretch a wait.
/// </summary>
internal sealed class SolusWaiter
{
    /// <summary>
    /// The clock the wait is measured on and paused by.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// Initializes the waiter.
    /// </summary>
    /// <param name="time">The clock the wait is measured on and paused by.</param>
    public SolusWaiter(TimeProvider time)
    {
        _time = time;
    }

    /// <summary>
    /// Waits until a condition on the server holds.
    /// </summary>
    /// <param name="read">Reads the server; a <c>NotFound</c> failure means the panel no longer holds it.</param>
    /// <param name="reached">
    /// The condition, given the server or <see langword="null"/> when the panel no longer holds it.
    /// </param>
    /// <param name="limit">The longest the wait lasts.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the condition held within the limit.</returns>
    /// <exception cref="SolusApiException">A read was refused for another reason than a missing server, or was thrown.</exception>
    public async Task<bool> UntilAsync(
        Func<CancellationToken, Task<SolusResult<SolusServer>>> read,
        Func<SolusServer?, bool> reached,
        TimeSpan limit,
        CancellationToken ct)
    {
        var started = _time.GetUtcNow();
        while (true)
        {
            var current = await read(ct);
            if (current.Failure is { } failure && failure != SolusFailure.NotFound)
            {
                throw new SolusApiException(SolusApiFailureKind.Unexpected, "the server could not be read while waiting");
            }

            if (reached(current.Failure is null ? current.Value : null))
            {
                return true;
            }

            if (_time.GetUtcNow() - started + SolusPolling.Interval > limit)
            {
                return false;
            }

            await Task.Delay(SolusPolling.Interval, _time, ct);
        }
    }
}
