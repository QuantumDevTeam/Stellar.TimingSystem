using Stellar.Kernel.Timing;
using Stellar.TimingSystem.Sources;
using Stellar.TimingSystem.Tools;

using CoreTiming = Stellar.Core.Timing.TimingSystem;

namespace Stellar.TimingSystem.Tests;

public sealed class ToolTests
{
    private readonly ManualTimeSource _source = new();
    private readonly IClock _clock;

    public ToolTests()
    {
        _clock = new CoreTiming(_source).CreateClock("Game");
    }

    [Fact]
    public void AStopwatch_DoesNotCountThePause()
    {
        var run = ClockStopwatch.StartNew(_clock);
        _source.Advance(2);
        _clock.Pause();
        _source.Advance(10);
        _clock.Resume();
        _source.Advance(1);

        run.Elapsed.Should().Be(3);
    }

    [Fact]
    public void ACooldown_LetsOneThrough_HoweverManyAsk()
    {
        var shot = new Cooldown(_clock, 1);
        for (int round = 0; round < 50; round++)
        {
            int used = 0;
            Parallel.For(0, 64, _ =>
            {
                if (shot.TryUse())
                {
                    Interlocked.Increment(ref used);
                }
            });
            used.Should().Be(1);
            shot.Remaining.Should().Be(1);
            _source.Advance(0.5);
            shot.TryUse().Should().BeFalse();
            _source.Advance(0.5);
            shot.IsReady.Should().BeTrue();
        }

        shot.TryUse();
        shot.Reset();
        shot.TryUse().Should().BeTrue();
    }

    [Fact]
    public void AManualTime_NeverGoesBack()
    {
        _source.Advance(2).Should().Be(2);

        foreach (double step in new[] { -1, double.NaN, double.PositiveInfinity })
        {
            FluentActions.Invoking(() => _source.Advance(step)).Should().Throw<ArgumentOutOfRangeException>();
        }

        _source.Now.Should().Be(2);
    }

    [Fact]
    public void ATimeSet_ChangesNeitherACooldownNorAStopwatch()
    {
        var timing = new Core.Timing.TimingSystem(_source);
        IClock game = timing.CreateClock("Game");
        _source.Advance(10);
        var cooldown = new Cooldown(game, 2);
        cooldown.TryUse().Should().BeTrue();
        ClockStopwatch watch = ClockStopwatch.StartNew(game);

        game.Time = 1;
        cooldown.Remaining.Should().Be(2);
        game.Time = 500;
        cooldown.IsReady.Should().BeFalse();
        _source.Advance(2);

        cooldown.IsReady.Should().BeTrue();
        watch.Elapsed.Should().Be(2);
    }
}
