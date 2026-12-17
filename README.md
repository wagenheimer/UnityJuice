# Juice Kit (`com.wagenheimer.juice`)

Reusable game feel ("juice") for Unity games: time effects, UI punches, a combo pitch ladder and
haptics on iOS, Android and gamepads. First extracted from *Forgotten Tales: Day of the Dead*.

## Install

```json
"com.wagenheimer.juice": "https://github.com/wagenheimer/UnityJuice.git#v0.1.0"
```

Requires **DOTween** (the `DOTween.dll` plugin, auto-referenced). Haptics need **More Mountains Feel**
(paid, Asset Store), imported into each game under `Assets/Feel`. Feel's code is never part of this
package.

When Feel is present, the editor script `JuiceFeelDefine` adds `JUICE_FEEL` to every build target and
the `Wagenheimer.Juice.Feel` assembly compiles, registering Nice Vibrations as the haptics backend.
Without Feel the core still works and haptics do nothing.

## API

| Class | What it does |
|---|---|
| `JuiceSettings` | Global knobs (delegates): `Intensity` (0-2, default 1), `TimeEffectsEnabled`, `HapticsEnabled`, `Camera` |
| `JuiceTime.HitStop(seconds)` | Near freeze (timeScale 0.05) for a few frames, capped at 0.15 s; overlapping calls extend it |
| `JuiceTime.SlowMotion(scale, seconds)` | Slow motion for real seconds; only from normal speed, restored on unscaled time, never overrides a pause |
| `JuiceTween.Punch(transform, amount, duration)` | Scale punch that replaces only its own earlier punch (does not kill moves/flips on the same transform) |
| `JuiceTween.Bump(hudLabel, amount)` | Short unscaled punch for HUD counters when points/coins land |
| `JuicePitch.Ladder(step, semitones, maxSteps)` | Pitch multiplier for streaks (default 0.75 semitone per step, up to ~1 octave) |
| `JuiceHaptics.Play(HapticKind)` | Light/Medium/Heavy/Success/Failure/Selection, throttled (60 ms); `Override` lets the game take a pulse first (e.g. gamepad rumble through Rewired) |

## Example

```csharp
using Wagenheimer.Juice;

JuiceSettings.HapticsEnabled = () => save.Vibration;
MasterAudio.PlaySound("match", 1f, JuicePitch.Ladder(combo));
JuiceHaptics.Play(HapticKind.Light);
if (lastCard) JuiceTime.SlowMotion(0.35f, 0.45f);
JuiceTween.Bump(scoreLabel.transform);
```

## Testing

There is no device-free way to feel haptics: test Light/Medium/Heavy on an iPhone (7 or newer) and an
Android phone. In the editor, `JuiceHaptics.Backend != null` in Play mode confirms Feel was detected.

## Roadmap

- Camera push/zoom punch and shake helpers (today in the game's `BoardFx`).
- Feel `MMF_Player` preset prefabs (milestone, impact, mistake) as Samples.
