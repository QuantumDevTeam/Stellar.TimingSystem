using Stellar.Kernel.Timing;
using Stellar.TimingSystem.Clocks;

using ITimer = Stellar.Kernel.Timing.ITimer;

namespace Stellar.TimingSystem.Tests;

/// <summary>
/// The effects, on the real loop and clocks of the engine.
/// </summary>
public sealed class ClockEffectsTests
    : IDisposable
{
    private readonly PipelineRig _rig = new();
    private readonly ClockEffects _effects;
    private readonly IClock _game;

    public ClockEffectsTests()
    {
        _effects = new ClockEffects(_rig.Pipeline);
        _game = _rig.Timing.CreateClock("Game");
    }

    public void Dispose()
    {
        _rig.Dispose();
    }

    [Fact]
    public void Holds_CountTheirOwners()
    {
        IDisposable menu = _effects.Hold(_game);
        IDisposable dialog = _effects.Hold(_game);

        menu.Dispose();
        menu.Dispose();
        _game.IsPaused.Should().BeTrue("the dialog is still there");
        dialog.Dispose();
        _game.IsPaused.Should().BeFalse();

        _game.Pause();
        _effects.Hold(_game).Dispose();
        _game.IsPaused.Should().BeTrue("it was paused before");
    }

    [Fact]
    public void AHold_MayBeTakenByWhoHearsOfThePause()
    {
        IDisposable? second = null;
        _game.Changed += clock => second ??= _effects.Hold(clock);

        _effects.Hold(_game).Dispose();
        _game.IsPaused.Should().BeTrue("the second one is still there");

        second!.Dispose();
        _game.IsPaused.Should().BeFalse();
    }

    [Fact]
    public void AFreeze_IsMeasuredByTheClockAbove()
    {
        IClock world = _rig.Timing.CreateClock("World", _game);
        _rig.Frame();
        _effects.Freeze(world, 1);

        _game.Scale = 0.5;
        _rig.Frame(1);
        world.IsPaused.Should().BeTrue("half a second of the game has passed");
        _game.Pause();
        _rig.Frame(10);
        world.IsPaused.Should().BeTrue("the game stands");

        _game.Resume();
        _rig.Frame(1);
        world.IsPaused.Should().BeFalse();
    }

    [Fact]
    public void AFreeze_IsMeasuredByAnotherClock_OrEndedByHand()
    {
        IClock music = _rig.Timing.CreateClock("Music", scale: 2);
        _rig.Frame();
        _effects.Freeze(_game, 1, music);
        _rig.Frame(0.5);
        _game.IsPaused.Should().BeFalse("a second of the music has passed");

        _effects.Freeze(_game, 100).Dispose();
        _game.IsPaused.Should().BeFalse();
    }

    [Fact]
    public void AScale_ComesSmoothly_AndANewerOneTakesOver()
    {
        _rig.Frame();
        ITimer slow = _effects.ScaleTo(_game, 0, 1, easing: part => part);
        _rig.Frame(0.25);
        _game.Scale.Should().Be(0.75);
        _rig.Frame(0.25);
        _game.Scale.Should().Be(0.5);

        ITimer back = _effects.ScaleTo(_game, 1, 1, easing: part => part);
        slow.IsActive.Should().BeFalse();
        _rig.Frame(0.5);
        _game.Scale.Should().Be(0.75);
        _rig.Frame(5);

        _game.Scale.Should().Be(1);
        back.IsActive.Should().BeFalse("it has come");
        _game.Scale = 3;
        _rig.Frame(1);
        _game.Scale.Should().Be(3);
    }

    [Fact]
    public void AScale_OverNoTime_ComesWithTheNextFrame()
    {
        _rig.Frame();
        _effects.ScaleTo(_game, 0.2, 0);
        _rig.Frame(0.01);

        _game.Scale.Should().Be(0.2);
    }

    [Fact]
    public void AnEffect_IsNotMeasuredByTheClockItChanges()
    {
        IClock world = _rig.Timing.CreateClock("World", _game);

        FluentActions.Invoking(() => _effects.Freeze(_game, 1, _game)).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => _effects.ScaleTo(_game, 1, 1, world)).Should().Throw<ArgumentException>();
        _game.IsPaused.Should().BeFalse();
    }

    [Fact]
    public void TheSystemClock_HasNoEffects()
    {
        IClock system = _rig.Timing.System;

        FluentActions.Invoking(() => _effects.Hold(system)).Should().Throw<InvalidOperationException>();
        FluentActions.Invoking(() => _effects.Freeze(system, 1)).Should().Throw<InvalidOperationException>();
        FluentActions.Invoking(() => _effects.ScaleTo(system, 1, 1)).Should().Throw<InvalidOperationException>();
    }
}
