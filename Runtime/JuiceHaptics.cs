using System;
using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>Haptic strength/meaning. Impacts scale with the event; Success/Failure are patterns.</summary>
    public enum HapticKind { Light, Medium, Heavy, Success, Failure, Selection }

    /// <summary>
    /// Haptics entry point for games. Throttles pulses (a fast streak would blur into a buzz), honours
    /// <see cref="JuiceSettings.HapticsEnabled"/>, then hands the pulse to a backend:
    /// - with More Mountains Feel in the project (JUICE_FEEL, set automatically by the editor script),
    ///   <c>FeelHapticsBackend</c> registers itself and plays Nice Vibrations presets: iOS Core Haptics /
    ///   UIImpactFeedbackGenerator;
    /// - without Feel, JuiceIosHaptics (UIKit feedback generators) and JuiceAndroidHaptics (system Vibrator)
    ///   register themselves, so phones vibrate with no paid asset;
    /// - <see cref="Override"/> lets a game take a pulse first (e.g. gamepad rumble through Rewired) and
    ///   return true to skip the phone backend.
    /// Without a backend (editor, desktop without Feel), Play does nothing (no long Handheld.Vibrate buzz).
    /// </summary>
    public static class JuiceHaptics
    {
        /// <summary>
        /// Minimum real seconds between pulses; a closer one is dropped unless it is stronger than the last
        /// (an explosion right after a match tick must still be felt).
        /// </summary>
        public static float MinInterval = 0.06f;

        /// <summary>Phone/console backend; set by FeelHapticsBackend when Feel is present.</summary>
        public static Action<HapticKind> Backend;

        /// <summary>Optional game hook run first; return true when it handled the pulse (gamepad rumble...).</summary>
        public static Func<HapticKind, bool> Override;

        private static float _last = -1f;
        private static int _lastRank;

        // How much each kind matters when two pulses collide, in HapticKind order
        // (Light, Medium, Heavy, Success, Failure, Selection). Higher wins.
        private static readonly int[] Rank = { 1, 2, 4, 3, 3, 0 };

        public static void Play(HapticKind kind)
        {
            bool enabled;
            try { enabled = JuiceSettings.HapticsEnabled(); }
            catch (Exception) { enabled = true; }
            if (!enabled) return;

            var now = Time.unscaledTime;
            var rank = Rank[(int)kind];
            if (now - _last < MinInterval && rank <= _lastRank) return;
            _last = now;
            _lastRank = rank;

            if (Override != null && Override(kind)) return;
            Backend?.Invoke(kind);
        }
    }
}
