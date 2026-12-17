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
        private static void Register() => JuiceHaptics.Backend = Play;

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
