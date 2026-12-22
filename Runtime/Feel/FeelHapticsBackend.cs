using Lofelt.NiceVibrations;
using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// Plugs Nice Vibrations (shipped inside More Mountains Feel) into <see cref="JuiceHaptics"/>.
    /// Compiled only when JUICE_FEEL is defined (JuiceFeelDefine adds it when Feel is in the project);
    /// registers itself before the first scene loads, so games need no setup.
    /// Feel is a paid asset: it is imported by each game, never copied into this package.
    /// </summary>
    internal static class FeelHapticsBackend
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Android keeps the built-in JuiceAndroidHaptics (registered earlier, at AfterAssembliesLoaded).
            // Nice Vibrations' Android presets are ~10 ms clips: on phones without HD haptics (most of them,
            // plain ERM/LRA motors) they are not felt at all, which is how "vibration does nothing on Android"
            // was reported (22/12/2026). The native backend uses longer pulses and adapts to amplitude control.
            if (JuiceHaptics.Backend != null) return;
#endif
            JuiceHaptics.Backend = Play;
        }

        private static void Play(HapticKind kind)
        {
            HapticPatterns.PlayPreset(kind switch
            {
                HapticKind.Light => HapticPatterns.PresetType.LightImpact,
                HapticKind.Medium => HapticPatterns.PresetType.MediumImpact,
                HapticKind.Heavy => HapticPatterns.PresetType.HeavyImpact,
                HapticKind.Success => HapticPatterns.PresetType.Success,
                HapticKind.Failure => HapticPatterns.PresetType.Failure,
                _ => HapticPatterns.PresetType.Selection,
            });
        }
    }
}
