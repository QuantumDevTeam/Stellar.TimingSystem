# Stellar.TimingSystem

What a game does with the clocks of the engine: pauses with several owners, freezes, slow motion that comes smoothly, cooldowns, stopwatches and timers that can be paused; a time that goes by frames.

| | |
|---|---|
| Level | `CoreModule` |
| Descriptor | `Stellar.TimingSystem.stellar.module` |
| Needs | the contracts of the Kernel; the clocks come from `Stellar.Core`, the timers from the loop |

```csharp
IClockEffects effects = context.Engine!.Timing.Effects!;

using IDisposable menu = effects.Hold(game);    // goes on after the last hold
effects.Freeze(game, 0.08);                     // the pause of a strong hit
effects.ScaleTo(game, 0.2, 0.5);                // slow motion that comes smoothly
```

[The guide](Docs/index.md) explains it.

## Layout

```
Stellar.TimingSystem/
├── Stellar.TimingSystem.stellar.module   what the engine knows about the module
├── src/Managed/Stellar.TimingSystem/     the C# project
│   ├── Clocks/                           the effects on clocks
│   ├── Sources/                          times for clocks to go by: by frames, by hand
│   └── Tools/                            stopwatch, cooldown, a timer that can be paused
├── tests/Stellar.TimingSystem.Tests/     tests, on the real loop and clocks
├── Branding/Logo.svg                     the icon of the module: a placeholder
└── Docs/                                 the documentation site of the module
```

## Working on it

```powershell
stellar modules build Stellar.TimingSystem --tests
```
