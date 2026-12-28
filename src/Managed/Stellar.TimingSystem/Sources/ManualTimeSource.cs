using Stellar.Kernel.Timing;

namespace Stellar.TimingSystem.Sources;

/// <summary>
/// A time moved by hand: for tests, for a debugger that goes step by step, for a video drawn slower than it plays.
/// </summary>
/// <remarks>Safe to use from any thread. Nothing moves until somebody calls <see cref="Advance"/>.</remarks>
public sealed class ManualTimeSource
    : ITimeSource
{
    private readonly Lock _gate = new();
    private double _now;

    /// <inheritdoc/>
    public double Now
    {
        get
        {
            lock (_gate)
            {
                return _now;
            }
        }
    }

    /// <summary>
    /// Moves the time forward.
    /// </summary>
    /// <param name="seconds">The seconds.</param>
    /// <returns>The time reached.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown for a step that is negative, infinite or not a number: time
    /// never goes back.</exception>
    public double Advance(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }

        lock (_gate)
        {
            _now += seconds;
            return _now;
        }
    }
}
