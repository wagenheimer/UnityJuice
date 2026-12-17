using DG.Tweening;
using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// Time-scale effects: hit-stop (a near freeze of a few frames that sells an impact) and slow motion
    /// (a short dramatic moment, e.g. the last card of a board). Both only start from normal speed, so
    /// they never fight a pause menu (timeScale 0) or debug speed keys, and both restore the time scale
    /// on unscaled time. Scaled by <see cref="JuiceSettings.Intensity"/>; off when
    /// <see cref="JuiceSettings.TimeEffectsEnabled"/> is false.
    /// </summary>
    public static class JuiceTime
    {
        /// <summary>Time scale during a hit-stop: 5% speed reads as a freeze without stopping physics.</summary>
        public const float HitStopTimeScale = 0.05f;

        /// <summary>Longest hit-stop in real seconds, whatever the intensity (longer feels like lag).</summary>
        public const float MaxHitStop = 0.15f;

        private static Tween _tween;
        private static float _activeScale = -1f;

        /// <summary>Freezes the game for <paramref name="seconds"/> (x Intensity, capped). Overlapping calls extend it.</summary>
        public static void HitStop(float seconds)
        {
            var real = Mathf.Min(seconds * JuiceSettings.SafeIntensity, MaxHitStop);
            Run(HitStopTimeScale, real, allowExtend: true);
        }

        /// <summary>
        /// Plays the game at <paramref name="timeScale"/> (e.g. 0.35) for <paramref name="seconds"/> of real
        /// time; Intensity above 1 does not lengthen it.
        /// </summary>
        public static void SlowMotion(float timeScale, float seconds)
        {
            Run(timeScale, seconds * Mathf.Min(1f, JuiceSettings.SafeIntensity), allowExtend: false);
        }

        private static void Run(float scale, float realSeconds, bool allowExtend)
        {
            if (realSeconds <= 0f || !SafeEnabled()) return;

            var running = _tween != null && _tween.IsActive();
            var extending = allowExtend && running && Mathf.Approximately(Time.timeScale, _activeScale);
            if (!extending && !Mathf.Approximately(Time.timeScale, 1f)) return;

            _tween?.Kill();
            _activeScale = scale;
            Time.timeScale = scale;
            _tween = DOVirtual.DelayedCall(realSeconds, Restore).SetUpdate(true);
        }

        private static void Restore()
        {
            _tween = null;
            // Only undo our own change: if something else (pause, debug key) set the scale meanwhile, keep it.
            if (Mathf.Approximately(Time.timeScale, _activeScale)) Time.timeScale = 1f;
            _activeScale = -1f;
        }

        private static bool SafeEnabled()
        {
            try { return JuiceSettings.TimeEffectsEnabled(); }
            catch (System.Exception) { return true; }
        }
    }
}
