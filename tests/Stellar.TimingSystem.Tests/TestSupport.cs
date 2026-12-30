using System.Reflection;

using Stellar.Kernel.FailureSystem;
using Stellar.Kernel.Lifecycle;
using Stellar.Runtime.Lifecycle;
using Stellar.Runtime.Pipelines;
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
/// The real pipeline of the runtime on the real clocks, with a time moved by hand.
/// </summary>
internal sealed class PipelineRig
    : IDisposable
{
    private readonly EngineControl _control = new();

    public PipelineRig()
    {
        Timing = new CoreTiming(Source, 0);
        Pipeline = new Pipeline("Main", Timing.Engine, new Catcher(FailureKind.Engine), _control) { MaxDeltaTime = 0 };
    }

    public ManualTimeSource Source { get; } = new();

    public CoreTiming Timing { get; }

    public Pipeline Pipeline { get; }

    public void Frame(double seconds = 0)
    {
        Source.Advance(seconds);
        Pipeline.Begin();
        foreach (IStage stage in Pipeline.Stages)
        {
            Pipeline.Run(stage).GetAwaiter().GetResult();
        }

        Pipeline.End();
    }

    public void Dispose()
    {
        _control.Dispose();
    }
}
