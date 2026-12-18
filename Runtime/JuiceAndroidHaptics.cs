#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// Built-in Android backend for <see cref="JuiceHaptics"/>, so phones vibrate without More Mountains Feel
    /// (paid asset). Uses the system Vibrator with amplitude control (VibrationEffect, Android 8+) and falls back
    /// to a plain timed buzz on older phones.
    ///
    /// Order matters: this registers at AfterAssembliesLoaded, Feel's backend at BeforeSceneLoad, so when Feel
    /// is in the project it simply replaces this one. iOS has no public pulse API without native code, so
    /// without Feel iOS stays silent (Handheld.Vibrate there is one long fixed buzz, which feels wrong).
    ///
    /// The VIBRATE permission is added to the manifest by Unity because Handheld.Vibrate is referenced below.
    /// </summary>
    internal static class JuiceAndroidHaptics
    {
        private const int OneShotMinSdk = 26;   // VibrationEffect.createOneShot / createWaveform exist from Android 8.0

        private static AndroidJavaObject _vibrator;
        private static AndroidJavaClass _effect;
        private static int _sdk;
        private static bool _failed;

        // Each pulse = alternating pause/vibrate lengths in ms (index 0 is the initial pause) + amplitudes 1-255
        // for the vibrate steps. Lengths are short on purpose: this is a tick under the finger, not a buzz.
        private static readonly long[] LightT = { 0, 12 };
        private static readonly int[] LightA = { 0, 70 };
        private static readonly long[] MediumT = { 0, 20 };
        private static readonly int[] MediumA = { 0, 140 };
        private static readonly long[] HeavyT = { 0, 35 };
        private static readonly int[] HeavyA = { 0, 255 };
        private static readonly long[] SelectionT = { 0, 8 };
        private static readonly int[] SelectionA = { 0, 50 };
        private static readonly long[] SuccessT = { 0, 20, 60, 35 };          // two rising taps
        private static readonly int[] SuccessA = { 0, 120, 0, 220 };
        private static readonly long[] FailureT = { 0, 40, 50, 40, 50, 60 };  // three heavy taps
        private static readonly int[] FailureA = { 0, 200, 0, 200, 0, 255 };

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
                if (!Init()) return;
                long[] t; int[] a;
                switch (kind)
                {
                    case HapticKind.Light: t = LightT; a = LightA; break;
                    case HapticKind.Medium: t = MediumT; a = MediumA; break;
                    case HapticKind.Heavy: t = HeavyT; a = HeavyA; break;
                    case HapticKind.Success: t = SuccessT; a = SuccessA; break;
                    case HapticKind.Failure: t = FailureT; a = FailureA; break;
                    default: t = SelectionT; a = SelectionA; break;
                }

                if (_sdk >= OneShotMinSdk)
                {
                    using (var effect = t.Length == 2
                               ? _effect.CallStatic<AndroidJavaObject>("createOneShot", t[1], a[1])
                               : _effect.CallStatic<AndroidJavaObject>("createWaveform", t, a, -1))
                        _vibrator.Call("vibrate", effect);
                }
                else
                {
                    _vibrator.Call("vibrate", t[t.Length - 1]);   // old phones: no amplitude, just a short buzz
                }
            }
            catch (Exception)
            {
                _failed = true;   // no vibrator / blocked by the device: stop trying instead of spamming exceptions
            }
        }

        private static bool Init()
        {
            if (_vibrator != null) return true;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                _sdk = version.GetStatic<int>("SDK_INT");
            if (_sdk >= OneShotMinSdk) _effect = new AndroidJavaClass("android.os.VibrationEffect");
            if (_vibrator == null || !_vibrator.Call<bool>("hasVibrator")) { _failed = true; return false; }
            return true;
        }

        // Never called: its only job is to make Unity add android.permission.VIBRATE to the manifest, which it
        // does when it sees Handheld.Vibrate used in a script.
        private static void KeepPermission() => Handheld.Vibrate();
    }
}
#endif
