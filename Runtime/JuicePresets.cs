using System;
using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// Plays a feedback preset (a prefab authored with More Mountains Feel's MMF_Player) at a position,
    /// optionally bound to a target transform. The core kit does not know Feel: the
    /// Wagenheimer.Juice.Feel assembly (compiled only with JUICE_FEEL) registers <see cref="Player"/>
    /// before the first scene loads, the same way <see cref="JuiceHaptics.Backend"/> is filled.
    ///
    /// Preset convention (see Samples~/FeelPresets and the README):
    /// - the MMF_Player's first feedback is an MMF_ReferenceHolder; feedbacks that animate "the target"
    ///   use target acquisition mode FirstReferenceHolder, so one runtime call retargets them all;
    /// - no sound or haptic feedbacks inside presets: games keep those in their own audio/haptics path
    ///   (options gates, gamepad rumble), and Juice plays them next to the preset.
    ///
    /// Without Feel, <see cref="Play"/> returns false and the caller runs its own fallback tween.
    /// </summary>
    public static class JuicePresets
    {
        /// <summary>
        /// Backend: (preset prefab, world position, target or null, intensity) → true when it played.
        /// Set by the Feel bridge; games normally never touch it.
        /// </summary>
        public static Func<GameObject, Vector3, Transform, float, bool> Player;

        /// <summary>
        /// Plays <paramref name="preset"/> scaled by <paramref name="intensity"/> × <see cref="JuiceSettings.Intensity"/>.
        /// Returns false (so the caller can fall back) when there is no backend, no preset, or the
        /// global intensity is 0 (effects off: nothing should move either).
        /// </summary>
        public static bool Play(GameObject preset, Vector3 position, Transform target = null, float intensity = 1f)
        {
            if (preset == null || Player == null) return false;
            var scaled = intensity * JuiceSettings.SafeIntensity;
            if (scaled <= 0f) return true; // handled: effects are off, the fallback must not run either
            try
            {
                return Player(preset, position, target, scaled);
            }
            catch (Exception e)
            {
                // A broken preset must never break gameplay: log once per call and let the caller fall back.
                Debug.LogWarning($"[Juice] Preset '{preset.name}' failed: {e.Message}");
                return false;
            }
        }
    }
}
