using System.Reflection;

using Stellar.Kernel.FailureSystem;
using Stellar.Kernel.Lifecycle;
using Stellar.Runtime.Lifecycle;
using Stellar.Runtime.Phasing;
using Stellar.TimingSystem.Sources;

using CoreTiming = Stellar.Core.Timing.TimingSystem;

namespace Stellar.TimingSystem.Tests;

/// <summary>
/// An implementation of a contract that answers with a delegate.
/// </summary>
public class Stub
    : DispatchProxy
{
    private Func<string, object?[], object?> _answer = (_, _) => null;

    public static T Of<T>(Func<string, object?[], object?> answer)
        where T : class
    {
        T proxy = Create<T, Stub>();
        ((Stub)(object)proxy)._answer = answer;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        return _answer(method!.Name, args ?? []);
    }
}

/// <summary>
/// The real phases of the runtime on the real clocks, with a time moved by hand.
/// </summary>
internal sealed class PhasesRig
    : IDisposable
{
    private readonly EngineControl _control = new();

    public PhasesRig()
    {
        Timing = new CoreTiming(Source, 0);
        Phases = new Phases("Main", Timing.Engine, new Catcher(FailureKind.Engine), _control) { MaxDeltaTime = 0 };
    }

    public ManualTimeSource Source { get; } = new();

    public CoreTiming Timing { get; }

    public Phases Phases { get; }

    public void Frame(double seconds = 0)
    {
        Source.Advance(seconds);
        Phases.Begin();
        foreach (FramePhase phase in Enum.GetValues<FramePhase>())
        {
            Phases.Run(phase);
        }

        Phases.End();
    }

    public void Dispose()
    {
        _control.Dispose();
    }
}
