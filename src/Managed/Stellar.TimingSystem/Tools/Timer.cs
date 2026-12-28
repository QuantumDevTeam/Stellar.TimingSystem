using Stellar.Kernel.Lifecycle;
using Stellar.Kernel.Timing;

using ITimer = Stellar.Kernel.Timing.ITimer;

namespace Stellar.TimingSystem.Tools;

/// <summary>
/// A timer of a loop that can be paused, started again, and says how long is left.
/// </summary>
/// <remarks>
/// It has no clockwork of its own: <see cref="IMainLoop.Schedule"/> runs it, on the thread of the loop. A pause takes
/// it off the loop and remembers what was left. Safe to use from any thread, its own callback included.
/// </remarks>
public sealed class Timer
    : ITimer
{
    private readonly IMainLoop _loop;
    private readonly Action _callback;
    private readonly Lock _gate = new();

    private double _delay;
    private double _left;
    private ulong _runs;
    private bool _running;

    // What waits on the loop: null while paused, and after the end
    private ITimer? _scheduled;

    /// <summary>
    /// Makes a timer and starts it.
    /// </summary>
    /// <param name="loop">The loop that runs it.</param>
    /// <param name="delay">The seconds of the clock before it runs.</param>
    /// <param name="callback">The work.</param>
    /// <param name="clock">The clock; the clock of the loop by default.</param>
    /// <param name="period">Seconds of the clock between two runs, or 0 to run once.</param>
    public Timer(IMainLoop loop, double delay, Action callback, IClock? clock = null, double period = 0)
    {
        ArgumentNullException.ThrowIfNull(loop);
        ArgumentNullException.ThrowIfNull(callback);

        _loop = loop;
        _callback = callback;
        Clock = clock ?? loop.Clock;
        Period = period;

        Restart(delay);
    }

    /// <inheritdoc/>
    public IClock Clock { get; }

    /// <inheritdoc/>
    public double Period { get; }

    /// <summary>
    /// Gets whether it is paused itself. A pause of its clock holds it too, and is not told here.
    /// </summary>
    public bool IsPaused { get; private set; }

    /// <inheritdoc/>
    public bool IsActive
    {
        get
        {
            lock (_gate)
            {
                return !Clock.IsRemoved && (IsPaused || _scheduled is { IsActive: true });
            }
        }
    }

    /// <inheritdoc/>
    public ulong Runs
    {
        get
        {
            lock (_gate)
            {
                return _runs;
            }
        }
    }

    // Under the lock. While the callback of a repeating timer runs, the loop has not found the next run yet
    private double Left()
    {
        if (IsPaused)
        {
            return _left;
        }

        if (_scheduled is not { IsActive: true } scheduled)
        {
            return 0;
        }

        double left = scheduled.DueTime - Clock.Time;
        if (_running && left <= 0 && Period > 0)
        {
            left += (Math.Floor(-left / Period) + 1) * Period;
        }

        return Math.Max(0, left);
    }

    /// <summary>
    /// Gets the seconds of the clock left before it runs next; 0 when it will not.
    /// </summary>
    public double Remaining
    {
        get
        {
            lock (_gate)
            {
                return Left();
            }
        }
    }

    /// <inheritdoc/>
    /// <remarks>While it is paused: when it would run if it went on now.</remarks>
    public double DueTime => Clock.Time + Remaining;

    // On the thread of the loop
    private void Run(ITimer? scheduled)
    {
        lock (_gate)
        {
            // Paused or started again while the loop was on its way here
            if (scheduled is null || !ReferenceEquals(scheduled, _scheduled))
            {
                return;
            }

            _runs++;
            _running = true;
        }

        try
        {
            _callback();
        }
        finally
        {
            lock (_gate)
            {
                _running = false;
            }
        }
    }

    // Under the lock
    private void Schedule(double delay)
    {
        ITimer? scheduled = null;

        // ReSharper disable once AccessToModifiedClosure set before the lock is left, and Run takes the lock
        scheduled = _loop.Schedule(delay, () => Run(scheduled), Clock, Period);
        _scheduled = scheduled;
    }

    private void Withdraw()
    {
        _scheduled?.Cancel();
        _scheduled = null;
    }

    /// <summary>
    /// Pauses it: what is left stays. Nothing happens if it is paused or has ended.
    /// </summary>
    public void Pause()
    {
        lock (_gate)
        {
            if (IsPaused || _scheduled is not { IsActive: true } || (_running && Period <= 0))
            {
                return;
            }

            _left = Left();
            IsPaused = true;
            Withdraw();
        }
    }

    /// <summary>
    /// Goes on with what was left. Nothing happens if it is not paused.
    /// </summary>
    public void Resume()
    {
        lock (_gate)
        {
            if (!IsPaused)
            {
                return;
            }

            IsPaused = false;
            Schedule(_left);
        }
    }

    /// <summary>
    /// Starts it again from the beginning, also after it has ended, was cancelled or is paused.
    /// </summary>
    /// <param name="delay">The seconds of the clock before it runs; those it was last started with by default.</param>
    public void Restart(double? delay = null)
    {
        lock (_gate)
        {
            double seconds = delay ?? _delay;
            if (!double.IsFinite(seconds) || seconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(delay));
            }

            Withdraw();
            IsPaused = false;
            _delay = seconds;
            Schedule(seconds);
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        lock (_gate)
        {
            IsPaused = false;
            Withdraw();
        }
    }
}
