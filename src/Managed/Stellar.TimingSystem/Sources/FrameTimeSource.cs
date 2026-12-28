using Stellar.Core.Quantization;
using Stellar.Kernel.Lifecycle;
using Stellar.Kernel.Timing;

namespace Stellar.TimingSystem.Sources;

/// <summary>
/// A time that moves by the same step every frame, however long the frame took: for a video drawn slower than it plays,
/// for runs that are the same every time.
/// </summary>
/// <remarks>
/// Add it to a loop, on the system clock and after everything else: it moves at the end of a frame, so the whole frame
/// sees one time. While the loop is paused the time stands. Clocks that go by it stand for good once it leaves the
/// loop.
/// </remarks>
public sealed class FrameTimeSource
    : Quant<MetaQuant>, ITimeSource, IRenderable
{
    /// <summary>
    /// The name the module adds it under (<see cref="ITimingSystem.Sources"/>).
    /// </summary>
    public const string Name = "Frame";

    private double _step;
    private double _now;

    /// <summary>
    /// Makes a time that stands at 0.
    /// </summary>
    /// <param name="step">The seconds of a frame (<see cref="Step"/>).</param>
    public FrameTimeSource(double step)
        : base(new MetaQuant())
    {
        Step = step;
    }

    /// <summary>
    /// Gets or sets the seconds of a frame, from the next one on.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown for a step that is not above 0, or infinite.</exception>
    public double Step
    {
        get => Volatile.Read(ref _step);
        set
        {
            if (!double.IsFinite(value) || value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            Volatile.Write(ref _step, value);
        }
    }

    /// <inheritdoc/>
    public double Now => Volatile.Read(ref _now);

    /// <inheritdoc/>
    public void Render(in FrameContext context)
    {
    }

    /// <inheritdoc/>
    public void PostRender(in FrameContext context)
    {
        Volatile.Write(ref _now, _now + Step);
    }
}
