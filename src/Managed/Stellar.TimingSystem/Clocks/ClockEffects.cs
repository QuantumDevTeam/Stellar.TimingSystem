using System.Runtime.CompilerServices;

using Stellar.Kernel.Lifecycle;
using Stellar.Kernel.Timing;

using ITimer = Stellar.Kernel.Timing.ITimer;

namespace Stellar.TimingSystem.Clocks;

/// <summary>
/// The effects on clocks, made of timers.
/// </summary>
/// <param name="timers">Run the steps of the effects: a step every frame, so the timers of the phases.</param>
internal sealed class ClockEffects(ITimers timers)
    : IClockEffects
{
    // A timer with a period next to nothing runs once a frame
    private const double EveryFrame = double.Epsilon;

    private readonly ClockHolds _holds = new();

    // The last change of scale of each clock; weak, so a clock nobody uses goes away
    private readonly ConditionalWeakTable<IClock, ITimer> _scaling = [];
    private readonly Lock _gate = new();

    private static double Smooth(double part)
    {
        return part * part * (3 - 2 * part);
    }

    // The clock that measures an effect on another one. It must go on whatever happens to that one
    // ReSharper disable once ParameterOnlyUsedForPreconditionCheck.Local
    private static IClock Measure(IClock clock, double seconds, IClock? measuredBy)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (!(seconds >= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }

        if (clock.Parent is not { } parent)
        {
            throw new InvalidOperationException($"The clock {clock.Name} is never paused or scaled");
        }

        for (IClock? above = measuredBy; above is not null; above = above.Parent)
        {
            if (ReferenceEquals(above, clock))
            {
                throw new ArgumentException(
                    $"The clock {measuredBy!.Name} would change with {clock.Name}: it cannot measure it",
                    nameof(measuredBy));
            }
        }

        return measuredBy ?? parent;
    }

    /// <inheritdoc/>
    public IDisposable Hold(IClock clock)
    {
        return _holds.Hold(clock);
    }

    /// <inheritdoc/>
    public IDisposable Freeze(IClock clock, double seconds, IClock? measuredBy = null)
    {
        IClock measure = Measure(clock, seconds, measuredBy);

        IDisposable hold = _holds.Hold(clock);
        timers.Schedule(seconds, hold.Dispose, measure);
        return hold;
    }

    /// <inheritdoc/>
    public ITimer ScaleTo(
        IClock clock, double scale, double seconds, IClock? measuredBy = null,
        Func<double, double>? easing = null)
    {
        if (!(scale >= 0) || double.IsInfinity(scale))
        {
            throw new ArgumentOutOfRangeException(nameof(scale));
        }

        IClock measure = Measure(clock, seconds, measuredBy);

        Func<double, double> ease = easing ?? Smooth;

        lock (_gate)
        {
            if (_scaling.TryGetValue(clock, out ITimer? running))
            {
                running.Cancel();
            }

            double from = clock.Scale;
            double start = measure.Elapsed;
            ITimer? timer = null;
            timer = timers.Schedule(0, Step, measure, EveryFrame);
            _scaling.AddOrUpdate(clock, timer);
            return timer;

            void Step()
            {
                double part = seconds > 0 ? Math.Clamp((measure.Elapsed - start) / seconds, 0, 1) : 1;

                lock (_gate)
                {
                    // A newer one may have taken over while this step was on its way
                    // ReSharper disable once AccessToModifiedClosure
                    if (!timer!.IsActive)
                    {
                        return;
                    }

                    if (part >= 1 || clock.IsRemoved)
                    {
                        // ReSharper disable once AccessToModifiedClosure
                        timer.Cancel();
                    }

                    clock.Scale = part < 1 ? Math.Max(0, from + (scale - from) * ease(part)) : scale;
                }
            }
        }
    }
}
