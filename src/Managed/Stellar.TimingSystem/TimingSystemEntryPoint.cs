using Stellar.Core.Settings;
using Stellar.Kernel.Configuration;
using Stellar.Kernel.EntryPoint;
using Stellar.Kernel.Lifecycle;
using Stellar.Kernel.LoggingSystem;
using Stellar.Kernel.Timing;
using Stellar.TimingSystem.Clocks;
using Stellar.TimingSystem.Sources;

namespace Stellar.TimingSystem;

/// <summary>
/// Gives the clocks of the engine their effects (<see cref="ITimingSystem.Effects"/>) and the time source
/// <see cref="FrameTimeSource"/> (<see cref="ITimingSystem.Sources"/>).
/// </summary>
/// <param name="configuration">The configuration of the module.</param>
[StellarEntryPoint]
public sealed class TimingSystemEntryPoint(RuntimeConfiguration configuration)
    : StellarEntryPoint(TimingSystemModule.Id, configuration)
{
    private ITimingSystem? _timing;
    private IPipeline? _pipeline;
    private ClockEffects? _effects;
    private FrameTimeSource? _frames;

    /// <inheritdoc />
    public override int Run<TContext>(ref readonly TContext context)
    {
        if (context.Engine is not { } engine)
        {
            return 1;
        }

        TimingSystemSettings settings = OptionReader.Read<TimingSystemSettings>(RuntimeConfiguration);
        foreach (string problem in settings.Problems)
        {
            context.Logger?.Warning(problem);
        }

        _timing = engine.Timing;
        _pipeline = engine.MainPipeline;

        _effects = new ClockEffects(_pipeline);
        _timing.Effects = _effects;

        // Moves after everyone, so a frame sees one time
        _frames = new FrameTimeSource(settings.FrameStep);
        _pipeline.Ended += _frames.Advance;
        _timing.Sources.Set(FrameTimeSource.Name, _frames);

        return 0;
    }

    private void Stop()
    {
        if (_timing is not { } timing)
        {
            return;
        }

        // Another module may have put its own there since
        if (ReferenceEquals(timing.Effects, _effects))
        {
            timing.Effects = null;
        }

        if (timing.Sources.TryGet(FrameTimeSource.Name, out ITimeSource? source) && ReferenceEquals(source, _frames))
        {
            timing.Sources.Remove(FrameTimeSource.Name);
        }

        if (_pipeline is { } pipeline)
        {
            pipeline.Ended -= _frames!.Advance;
        }

        _timing = null;
        _pipeline = null;
        _effects = null;
        _frames = null;
    }

    /// <inheritdoc />
    public override void RequestStop<TContext>(ref readonly TContext context)
    {
        Stop();
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        Stop();
    }
}
