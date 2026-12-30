using Stellar.Core.EntryPoints;
using Stellar.Kernel.Configuration;
using Stellar.Kernel.EntryPoint;
using Stellar.Kernel.Lifecycle;
using Stellar.Kernel.Timing;

namespace Stellar.TimingSystem.Tests;

public sealed class EntryPointTests
    : IDisposable
{
    private readonly PipelineRig _rig = new();

    public void Dispose()
    {
        _rig.Dispose();
    }

    private static TimingSystemEntryPoint Make()
    {
        return new TimingSystemEntryPoint(new RuntimeConfiguration { Settings = new Dictionary<string, string>() });
    }

    private static void Stop(TimingSystemEntryPoint entryPoint)
    {
        var context = new StopContext(null, StopReason.Regular);
        entryPoint.RequestStop(in context);
        entryPoint.Dispose();
    }

    private IEngineInstance Engine()
    {
        return Stub.Of<IEngineInstance>((member, _) => member switch
        {
            "get_Name" => "Main",
            "get_Timing" => _rig.Timing,
            "get_MainPipeline" => _rig.Pipeline,
            _ => null
        });
    }

    [Fact]
    public void Run_BringsTheEffects_AndStop_TakesThemBack()
    {
        TimingSystemEntryPoint entryPoint = Make();
        var context = new RunContext(null, engine: Engine());

        entryPoint.Run(in context).Should().Be(0);
        _rig.Timing.Effects.Should().NotBeNull();

        Stop(entryPoint);
        _rig.Timing.Effects.Should().BeNull();
    }

    [Fact]
    public void Run_BringsTheFrameTime_AndStop_TakesItBack()
    {
        var entryPoint = new TimingSystemEntryPoint(new RuntimeConfiguration
        {
            Settings = new Dictionary<string, string> { ["FrameStep"] = "0.5" }
        });
        var context = new RunContext(null, engine: Engine());
        entryPoint.Run(in context);
        IClock video = _rig.Timing.CreateClock("Video", _rig.Timing.System, source: _rig.Timing.Sources.Get("frame"));

        _rig.Timing.Engine.Pause();
        for (int frame = 0; frame < 4; frame++)
        {
            video.Time.Should().Be(frame * 0.5);
            _rig.Frame(7);
        }

        _rig.Timing.System.Time.Should().Be(28, "the other clocks go by the machine");

        Stop(entryPoint);
        _rig.Timing.Sources.Contains("Frame").Should().BeFalse();
        _rig.Frame(1);
        video.Time.Should().Be(2, "nobody moves it any more");
    }

    [Fact]
    public void Stop_LeavesTheEffectsOfAnother()
    {
        TimingSystemEntryPoint entryPoint = Make();
        var context = new RunContext(null, engine: Engine());
        entryPoint.Run(in context);
        IClockEffects others = Stub.Of<IClockEffects>((_, _) => null);
        _rig.Timing.Effects = others;

        Stop(entryPoint);
        _rig.Timing.Effects.Should().BeSameAs(others);
    }

    [Fact]
    public void Run_OutsideAnEngine_DoesNotStart_AndStillStops()
    {
        TimingSystemEntryPoint entryPoint = Make();
        var nothing = new RunContext(null);

        entryPoint.Run(in nothing).Should().NotBe(0);
        Stop(entryPoint);
    }

    [Fact]
    public void TheAssemblyIsTheModule()
    {
        typeof(TimingSystemModule).Assembly.GetName().Name.Should().Be(TimingSystemModule.Id);
    }
}
