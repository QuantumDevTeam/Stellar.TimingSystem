using Stellar.Kernel.Timing;

namespace Stellar.TimingSystem.Tools;

/// <summary>
/// Lets something happen once in a while: a shot, a sound, a warning in the log.
/// </summary>
/// <remarks>
/// Costs nothing between two uses: no timer runs. Of several threads that ask at once, one gets it.
/// </remarks>
/// <param name="clock">The clock it follows.</param>
/// <param name="duration">The seconds of the clock between two uses.</param>
public sealed class Cooldown(IClock clock, double duration)
{
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private double _readyAt = double.NegativeInfinity;

    /// <summary>
    /// Gets the seconds of the clock between two uses.
    /// </summary>
    public double Duration { get; } = duration >= 0
        ? duration
        : throw new ArgumentOutOfRangeException(nameof(duration));

    /// <summary>
    /// Gets the seconds of the clock left; 0 when it is ready.
    /// </summary>
    public double Remaining => Math.Max(0, Volatile.Read(ref _readyAt) - _clock.Elapsed);

    /// <summary>
    /// Gets whether it can be used now.
    /// </summary>
    public bool IsReady => Remaining <= 0;

    /// <summary>
    /// Uses it, if it is ready.
    /// </summary>
    /// <returns>Whether it was.</returns>
    public bool TryUse()
    {
        double readyAt = Volatile.Read(ref _readyAt);
        double elapsed = _clock.Elapsed;
        if (elapsed < readyAt)
        {
            return false;
        }

        // ReSharper disable once CompareOfFloatsByEqualityOperator whether another thread was first
        return Interlocked.CompareExchange(ref _readyAt, elapsed + Duration, readyAt) == readyAt;
    }

    /// <summary>
    /// Makes it ready at once.
    /// </summary>
    public void Reset()
    {
        Volatile.Write(ref _readyAt, double.NegativeInfinity);
    }
}
