# Stellar.TimingSystem

A `CoreModule` module of [StellarEngine](prometheus:stellar-engine): what a game does with the clocks of the engine. See [the README](../README.md) for the layout.

## Using it

Add `Stellar.TimingSystem` to `Dependencies` of your module or project descriptor, then:

```powershell
stellar modules sync
```

The module replaces nothing. The clocks belong to `Stellar.Core`, the timers to the pipeline of a loop; the module sets `IEngineInstance.Timing.Effects` (`IClockEffects`), `null` without it, and adds a time source, `Frame`.

## Effects

```csharp
IClockEffects effects = context.Engine!.Timing.Effects!;

IDisposable menu = effects.Hold(game);
menu.Dispose();

effects.Freeze(game, 0.08);
effects.ScaleTo(game, 0.2, 0.5);
```

| | |
|---|---|
| `Hold` | pauses the clock until the hold is disposed; with several holds it goes on after the last one |
| `Freeze` | a hold that ends by itself |
| `ScaleTo` | brings the scale to another over some time, a step every frame; a newer one takes over |

`Freeze` and `ScaleTo` go on with the frames: they need a loop that calls `engine.MainPipeline`.

### Whose seconds

The seconds of an effect are the seconds of a clock, not of the machine. By default it is the clock above: for a clock of the game that is the engine clock, so a paused engine keeps its freezes. Name another one if you need it:

```csharp
effects.Freeze(game, 1, measuredBy: music);
```

The clock that measures cannot be the one that changes, nor one below it: it would stop too and the effect would never end. If the clock that measures is removed, a freeze lasts until its hold is disposed.

The system clock has no effects: it is never paused or scaled.

## Tools

- `ClockStopwatch`: how long something took, by a clock. A pause does not count, nor does a time that is set.
- `Cooldown`: once in a while, however many threads ask.
- `Timer`: a timer that can be paused, started again, and says how long is left:

```csharp
var bomb = new Timer(engine.MainPipeline, 5, Explode, game);
bomb.Pause();        // 3 seconds left: they stay
bomb.Resume();
bomb.Restart(10);    // also after it has ended
```

It is an `ITimer`, run by the `ITimers` it was given: `engine.MainPipeline` for what the game does, on the thread of its frames; `engine.Timers` for the rest, on the main thread, whether there is a loop or not. If a pause is not needed, `Schedule` alone is enough. In a file that has `System.Threading` too, say which one you mean: `using Timer = Stellar.TimingSystem.Tools.Timer;`.

## Time sources

Every clock has a source of its seconds (`IClock.Source`): the machine by default. The module brings two more:

| | |
|---|---|
| `FrameTimeSource` | the same step every frame, however long the frame took: a video drawn slower than it plays, runs that are the same every time. The module adds it as `Frame` |
| `ManualTimeSource` | moves only when told: tests, a debugger that goes step by step. Make one and give it to a clock |

```csharp
IClock video = timing.CreateClock("Video", source: timing.Sources.Get("Frame"));

var steps = new ManualTimeSource();
video.Source = steps;    // this clock alone; it shows the time of the source
steps.Advance(0.5);
```

To start the system clock and the engine clock on one of them, name it in the settings:

```json
"Runtime": {
    "TimeSource": "Frame",
    "Stellar.TimingSystem:FrameStep": 0.02
}
```
