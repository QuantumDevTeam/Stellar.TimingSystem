using Stellar.Kernel.Timing;

using Timer = Stellar.TimingSystem.Tools.Timer;

namespace Stellar.TimingSystem.Tests;

public sealed class TimerTests
    : IDisposable
{
    private readonly PipelineRig _rig = new();
    private int _ran;

    public void Dispose()
    {
        _rig.Dispose();
    }

    private Timer Make(double delay, double period = 0, IClock? clock = null)
    {
        return new Timer(_rig.Pipeline, delay, () => _ran++, clock, period);
    }

    [Fact]
    public void APause_KeepsWhatIsLeft()
    {
        Timer timer = Make(5);
        _rig.Frame(2);

        timer.Pause();
        timer.Remaining.Should().Be(3);
        _rig.Frame(10);
        _ran.Should().Be(0);
        timer.IsActive.Should().BeTrue();

        timer.Resume();
        _rig.Frame(2);
        _ran.Should().Be(0);
        timer.Remaining.Should().Be(1);
        _rig.Frame(1);

        _ran.Should().Be(1);
        timer.Runs.Should().Be(1);
        timer.IsActive.Should().BeFalse();
        timer.Remaining.Should().Be(0);
    }

    [Fact]
    public void ARepeatingTimer_PausedInItsOwnCallback_WaitsAPeriodAfterThePause()
    {
        Timer? timer = null;
        timer = new Timer(_rig.Pipeline, 1, () =>
        {
            _ran++;
            timer!.Pause();
        }, period: 2);
        _rig.Frame(1);

        timer.IsPaused.Should().BeTrue();
        timer.Remaining.Should().Be(2);
        timer.Resume();
        _rig.Frame(1);
        _ran.Should().Be(1);
        _rig.Frame(1);

        _ran.Should().Be(2);
    }

    [Fact]
    public void ARestart_BeginsAgain_EvenAfterTheEnd()
    {
        Timer timer = Make(2);
        _rig.Frame(1);
        timer.Restart();
        _rig.Frame(1);
        _ran.Should().Be(0);
        _rig.Frame(1);
        _ran.Should().Be(1);

        timer.Restart(5);
        timer.Remaining.Should().Be(5);
        _rig.Frame(5);

        _ran.Should().Be(2);
    }

    [Fact]
    public void ARestart_FromItsOwnCallback_Works()
    {
        Timer? timer = null;
        timer = new Timer(_rig.Pipeline, 1, () =>
        {
            _ran++;
            timer!.Restart();
        });

        _rig.Frame(1);
        _rig.Frame(1);
        _rig.Frame(1);

        _ran.Should().Be(3);
    }

    [Fact]
    public void Cancelled_ItRunsNoMore()
    {
        Timer timer = Make(1, 1);
        _rig.Frame(1);
        timer.Pause();

        timer.Cancel();
        timer.Resume();
        _rig.Frame(5);

        _ran.Should().Be(1);
        timer.IsActive.Should().BeFalse();
    }

    [Fact]
    public void ATimeSet_ChangesNothingOfWhatIsLeft()
    {
        IClock game = _rig.Timing.CreateClock("Game");
        Timer timer = Make(5, clock: game);
        _rig.Frame(2);

        game.Time = 100;

        timer.Remaining.Should().Be(3);
        timer.DueTime.Should().Be(103);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    public void AWrongDelay_IsRefused(double delay)
    {
        Timer timer = Make(1);

        timer.Invoking(it => it.Restart(delay)).Should().Throw<ArgumentOutOfRangeException>();
        timer.IsActive.Should().BeTrue();
    }
}
