using System.Reflection;

using Stellar.Kernel.FailureSystem;
using Stellar.Kernel.Lifecycle;
using Stellar.Runtime.Lifecycle;
using Stellar.Runtime.Loop;
using Stellar.Runtime.Threading;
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
/// The real main loop of the runtime on the real clocks, with a time moved by hand.
/// </summary>
internal sealed class LoopRig
    : IDisposable
{
    private readonly MainThreadDispatcher _dispatcher = new();
    private readonly EngineControl _control = new();
    private readonly MainLoops _loops;

    public LoopRig()
    {
        Timing = new CoreTiming(Source, 0);
        _loops = new MainLoops(new MainLoopOptions { Name = "Main", MaxDeltaTime = 0 }, Timing, _dispatcher,
            new Catcher(FailureKind.Engine), _control);
    }

    public ManualTimeSource Source { get; } = new();

    public CoreTiming Timing { get; }

    public MainLoops Loops => _loops;

    public MainLoop Loop => _loops.PrimaryLoop;

    public void Frame(double seconds = 0)
    {
        Source.Advance(seconds);
        Loop.RunFrame();
    }

    public void Dispose()
    {
        _loops.Stop();
        _dispatcher.Dispose();
        _control.Dispose();
    }
}
