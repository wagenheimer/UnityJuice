# Juice Kit (`com.wagenheimer.juice`)

Reusable game feel ("juice") for Unity games: time effects, UI punches, a combo pitch ladder and
haptics on iOS, Android and gamepads. First extracted from *Forgotten Tales: Day of the Dead*.

## Install

```json
"com.wagenheimer.juice": "https://github.com/wagenheimer/UnityJuice.git#v0.1.0"
```

Requires **DOTween** (the `DOTween.dll` plugin, auto-referenced). Haptics work on phones out of the box;
**More Mountains Feel** (paid, Asset Store) is optional. When a game has it under `Assets/Feel`, the editor
script `JuiceFeelDefine` adds `JUICE_FEEL` to every build target and the `Wagenheimer.Juice.Feel` assembly
compiles. Feel's code is never part of this package.

Haptics backends:

| Platform | Without Feel | With Feel |
|---|---|---|
| iOS | `JuiceIosHaptics`: UIKit feedback generators (`Runtime/Plugins/iOS/JuiceHaptics.mm`) | Nice Vibrations |
| Android | `JuiceAndroidHaptics`: system Vibrator | `JuiceAndroidHaptics` too |
| Desktop, consoles | none; use `JuiceHaptics.Override` for gamepad rumble | Nice Vibrations |

Android always uses the built-in backend because Nice Vibrations' Android presets are ~10 ms clips that most
phone motors (no HD haptics) never make felt. The native pulses are 14-45 ms, and at least 28 ms per step on
phones without amplitude control. iPads have no haptic motor, so nothing plays there.

## API

| Class | What it does |
|---|---|
| `JuiceSettings` | Global knobs (delegates): `Intensity` (0-2, default 1), `TimeEffectsEnabled`, `HapticsEnabled`, `Camera` |
| `JuiceTime.HitStop(seconds)` | Near freeze (timeScale 0.05) for a few frames, capped at 0.15 s; overlapping calls extend it |
| `JuiceTime.SlowMotion(scale, seconds)` | Slow motion for real seconds; only from normal speed, restored on unscaled time, never overrides a pause |
| `JuiceTween.Punch(transform, amount, duration)` | Scale punch that replaces only its own earlier punch (does not kill moves/flips on the same transform) |
| `JuiceTween.Bump(hudLabel, amount)` | Short unscaled punch for HUD counters when points/coins land |
| `JuicePitch.Ladder(step, semitones, maxSteps)` | Pitch multiplier for streaks (default 0.75 semitone per step, up to ~1 octave) |
| `JuiceHaptics.Play(HapticKind)` | Light/Medium/Heavy/Success/Failure/Selection, throttled (60 ms, but a stronger pulse always gets through); `Override` lets the game take a pulse first (e.g. gamepad rumble through Rewired) |
| `JuiceCamera.Shake(strength)` | Camera shake scaled by `Intensity`; the game can plug its own shaker in `JuiceCamera.Shaker`, otherwise a short blendable DOTween kick is used |
| `JuiceCamera.Push(dir, distance)` / `ZoomPunch(amount)` | Blendable camera nudge toward a hit, and a quick zoom in/out (ortho size or FOV) restored even if killed |
| `JuicePresets.Play(prefab, position, target, intensity)` | Plays a Feel `MMF_Player` prefab on `target` (pooled, retargeted through its first `MMF_ReferenceHolder`); returns false when Feel or the prefab is missing so the game can fall back |
| `JuiceText.Get(tmp).PlayIn().Wave().Shine()` / `PlayOut(onDone)` | Per-letter TextMesh Pro animation (letters drop in with overshoot and tilt, bob in a wave, a shine sweeps across, letters rise away). Moves the text's own glyph vertices; sizes are shares of a letter's height; unscaled time; scaled by `Intensity` |
| `JuiceText.Style(tmp, outline, width, shadow)` / `Gradient(tmp, top, bottom)` | Sticker look on a material instance: thick outline + drop shadow (TMP underlay), and a vertical vertex gradient |

## Example

```csharp
using Wagenheimer.Juice;

JuiceSettings.HapticsEnabled = () => save.Vibration;
MasterAudio.PlaySound("match", 1f, JuicePitch.Ladder(combo));
JuiceHaptics.Play(HapticKind.Light);
if (lastCard) JuiceTime.SlowMotion(0.35f, 0.45f);
JuiceTween.Bump(scoreLabel.transform);
```

## Samples: Feel presets

`Samples~/FeelPresets` (Package Manager > Juice Kit > Samples > Import) has five `MMF_Player` prefabs:
`JuiceComboTier1-3` (scale punch, plus a wobble from tier 2), `JuiceLastCard` (wobble then squash) and
`JuiceMistake` (short squash). Each starts with an `MMF_ReferenceHolder` named *Target*, and every motion
feedback acquires its target from it, so one prefab can move any object. Reference the prefab in a field,
or move the imported prefabs into a `Resources/Feel` folder to load them by name:

```csharp
var preset = Resources.Load<GameObject>("Feel/JuiceComboTier2");
if (!JuicePresets.Play(preset, label.position, label)) JuiceTween.Punch(label, 0.5f, 0.6f);
```

The presets only move the target. Sound, haptics, flashes and camera stay in game code, so the game's
options (volume, vibration, "reduce effects") still apply.

## Testing

There is no device-free way to feel haptics: test Light/Medium/Heavy on an iPhone (7 or newer) and an
Android phone. In the editor, `JuiceHaptics.Backend != null` in Play mode confirms Feel was detected.
On Android, logcat shows `[JuiceHaptics] Android vibration ready (SDK n, amplitude control true/false)` on
the first pulse, or why vibration was turned off.

## Roadmap

- More presets (impact, reward) and a preview window for them.
