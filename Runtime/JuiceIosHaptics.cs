#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// Built-in iOS backend for <see cref="JuiceHaptics"/>, so iPhones vibrate without More Mountains Feel
    /// (paid asset). Calls UIKit's feedback generators through Runtime/Plugins/iOS/JuiceHaptics.mm.
    ///
    /// Order matters: this registers at AfterAssembliesLoaded and Feel's backend at BeforeSceneLoad, so a
    /// project that has Feel keeps using Nice Vibrations on iOS exactly as before.
    /// </summary>
    internal static class JuiceIosHaptics
    {
        private static bool _failed;

        [DllImport("__Internal")]
        private static extern void WagenheimerJuicePlayHaptic(int kind);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Register()
        {
            if (JuiceHaptics.Backend == null) JuiceHaptics.Backend = Play;
        }

        private static void Play(HapticKind kind)
        {
            if (_failed) return;
            try
            {
                // The native switch follows the order of HapticKind.
                WagenheimerJuicePlayHaptic((int)kind);
            }
            catch (Exception e)
            {
                // Haptics must never break gameplay: say why once and stay quiet afterwards.
                _failed = true;
                Debug.LogWarning("[JuiceHaptics] iOS haptics disabled: " + e.Message);
            }
        }
    }
}
#endif
