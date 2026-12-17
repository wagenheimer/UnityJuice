using System;
using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// Global knobs every Juice Kit effect reads. A game wires them once at startup (for example from its
    /// options or quality settings); everything has a safe default so the kit works unconfigured.
    /// </summary>
    public static class JuiceSettings
    {
        /// <summary>
        /// Multiplier for shake/zoom distance, hit-stop and slow-motion length and particle counts.
        /// 0 turns effects off, 1 is the designed strength, up to ~2 for "extra juicy". Default: 1.
        /// </summary>
        public static Func<float> Intensity = () => 1f;

        /// <summary>False disables hit-stop and slow motion (time scale changes). Default: on.</summary>
        public static Func<bool> TimeEffectsEnabled = () => true;

        /// <summary>
        /// Whether haptics may play (the game's "Vibration" option, a muted-sfx rule, etc.). Default: on.
        /// </summary>
        public static Func<bool> HapticsEnabled = () => true;

        /// <summary>Camera used by <see cref="JuiceCamera"/>. Default: Camera.main.</summary>
        public static Func<Camera> Camera = () => UnityEngine.Camera.main;

        internal static float SafeIntensity
        {
            get
            {
                try { return Mathf.Max(0f, Intensity()); }
                catch (Exception) { return 1f; } // a destroyed settings owner must not break gameplay
            }
        }
    }
}
