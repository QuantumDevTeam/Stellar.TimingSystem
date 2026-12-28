using Stellar.Kernel.Timing;

namespace Stellar.TimingSystem.Tools;

/// <summary>
/// Measures on any clock: a run measured on the clock of the game does not count the pause menu.
/// </summary>
/// <remarks>A value that never changes: copy it, read it from any thread.</remarks>
/// <param name="Clock">The clock.</param>
/// <param name="Start">How long the clock had run at the start (<see cref="IClock.Elapsed"/>): a time set later does
/// not count.</param>
public readonly record struct ClockStopwatch(IClock Clock, double Start)
{
    /// <summary>
    /// Starts to measure now.
    /// </summary>
    /// <param name="clock">The clock.</param>
    /// <returns>The stopwatch.</returns>
    public static ClockStopwatch StartNew(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return new ClockStopwatch(clock, clock.Elapsed);
    }

    /// <summary>
    /// Gets the seconds of the clock since the start.
    /// </summary>
    public double Elapsed => Clock.Elapsed - Start;
}
