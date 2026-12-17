using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace Wagenheimer.Juice.Editor
{
    /// <summary>
    /// Adds the JUICE_FEEL scripting define to every build target when More Mountains Feel is in the
    /// project (detected by its MMF_Player type), and removes it when Feel is gone. Feel's own installer
    /// only sets MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED for the active platform, so it cannot gate the
    /// Wagenheimer.Juice.Feel assembly on iOS/Android/Standalone builds alike.
    /// </summary>
    [InitializeOnLoad]
    internal static class JuiceFeelDefine
    {
        private const string Define = "JUICE_FEEL";

        private static readonly NamedBuildTarget[] Targets =
        {
            NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS,
            NamedBuildTarget.WebGL, NamedBuildTarget.NintendoSwitch, NamedBuildTarget.XboxOne,
            NamedBuildTarget.PS4, NamedBuildTarget.PS5,
        };

        static JuiceFeelDefine() => EditorApplication.delayCall += Sync;

        private static void Sync()
        {
            var hasFeel = TypeCache.GetTypesDerivedFrom<UnityEngine.MonoBehaviour>()
                .Any(t => t.FullName == "MoreMountains.Feedbacks.MMF_Player");

            foreach (var target in Targets)
            {
                string current;
                try { current = PlayerSettings.GetScriptingDefineSymbols(target); }
                catch (System.Exception) { continue; } // platform module not installed
                var symbols = current.Split(';').Where(s => s.Length > 0).ToList();
                var has = symbols.Contains(Define);
                if (has == hasFeel) continue;
                if (hasFeel) symbols.Add(Define); else symbols.Remove(Define);
                PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", symbols));
            }
        }
    }
}
