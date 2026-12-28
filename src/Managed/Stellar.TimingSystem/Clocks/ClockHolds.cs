using Stellar.Kernel.Timing;

namespace Stellar.TimingSystem.Clocks;

/// <summary>
/// Counts who holds a clock: it is paused by the first hold and goes on after the last.
/// </summary>
/// <remarks>
/// A clock paused by hand before the first hold stays paused after the last. <see cref="IClock.Pause"/> and
/// <see cref="IClock.Resume"/> called while it is held are not seen here: use holds for a clock with several owners.
/// </remarks>
internal sealed class ClockHolds
{
    private sealed class Entry
    {
        public int Count;
        public bool WasPaused;
    }

    private sealed class Handle(ClockHolds holds, IClock clock)
        : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                holds.Release(clock);
            }
        }
    }

    private readonly Lock _gate = new();
    private readonly Dictionary<IClock, Entry> _entries = new(ReferenceEqualityComparer.Instance);

    private void Release(IClock clock)
    {
        lock (_gate)
        {
            Entry entry = _entries[clock];
            if (--entry.Count > 0)
            {
                return;
            }

            _entries.Remove(clock);
            if (!entry.WasPaused)
            {
                clock.Resume();
            }
        }
    }

    /// <summary>
    /// Holds a clock.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown for a clock that cannot be paused.</exception>
    public IDisposable Hold(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (clock.Parent is null)
        {
            throw new InvalidOperationException($"The clock {clock.Name} is never paused");
        }

        lock (_gate)
        {
            if (_entries.TryGetValue(clock, out Entry? entry))
            {
                entry.Count++;
            }
            else
            {
                // Known before the pause: whoever listens to the clock may hold it too
                _entries.Add(clock, new Entry { Count = 1, WasPaused = clock.IsPaused });
                clock.Pause();
            }
        }

        return new Handle(this, clock);
    }
}
