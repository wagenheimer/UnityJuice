using System;
using DG.Tweening;
using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// Camera juice: shake, directional push and zoom punch, all scaled by <see cref="JuiceSettings.Intensity"/>
    /// and aimed at <see cref="JuiceSettings.Camera"/>.
    ///
    /// - <see cref="Shake"/> hands the work to <see cref="Shaker"/> when a game has its own shaker (for
    ///   example a matrix-based camera shake asset); otherwise it runs a short decaying DOTween shake.
    /// - <see cref="Push"/> uses blendable moves, so overlapping pushes add up and always return to the
    ///   starting position, and a matrix-based shaker composes on top.
    /// - <see cref="ZoomPunch"/> ignores a new punch while one is running, so the size never drifts.
    /// Moved here from Forgotten Tales' BoardFx (17/12/2026); the game now delegates to it.
    /// </summary>
    public static class JuiceCamera
    {
        /// <summary>
        /// Optional game shaker. Receives the final strength (caller strength × Intensity, 1 = the shaker's
        /// own default). Null → built-in DOTween shake.
        /// </summary>
        public static Action<float> Shaker;

        /// <summary>Built-in shake: distance in world units at strength 1, and its length in seconds.</summary>
        public static float FallbackShakeDistance = 10f;
        public static float FallbackShakeSeconds = 0.3f;

        // Built-in shake: number of back-and-forth kicks; each one decays toward zero.
        private const int FallbackShakeSteps = 6;

        private static Tween _zoomTween;

        /// <summary>
        /// Shakes the camera at <paramref name="strength"/> (1 = default) × Intensity. Does nothing at 0.
        /// </summary>
        public static void Shake(float strength = 1f)
        {
            var scale = strength * JuiceSettings.SafeIntensity;
            if (scale <= 0f) return;

            if (Shaker != null)
            {
                Shaker(scale);
                return;
            }

            var cam = SafeCamera();
            if (cam == null) return;
            // Pairs of blendable out/back moves: every kick returns to where it started, so the shake can
            // overlap a Push or another shake and the camera still ends exactly in place.
            var target = cam.transform;
            var step = FallbackShakeSeconds / (FallbackShakeSteps * 2f);
            var seq = DOTween.Sequence().SetTarget(target);
            for (var i = 0; i < FallbackShakeSteps; i++)
            {
                var decay = 1f - i / (float)FallbackShakeSteps;
                var kick = (Vector3)(UnityEngine.Random.insideUnitCircle.normalized * (FallbackShakeDistance * scale * decay));
                seq.Append(target.DOBlendableMoveBy(kick, step).SetEase(Ease.OutQuad));
                seq.Append(target.DOBlendableMoveBy(-kick, step).SetEase(Ease.InQuad));
            }
        }

        /// <summary>
        /// Nudges the camera <paramref name="distance"/> world units along <paramref name="direction"/>
        /// (× Intensity) in <paramref name="outDuration"/> seconds and eases back in <paramref name="backDuration"/>.
        /// </summary>
        public static void Push(Vector2 direction, float distance, float outDuration = 0.08f, float backDuration = 0.3f)
        {
            var cam = SafeCamera();
            if (cam == null || direction.sqrMagnitude < 1e-6f) return;

            var offset = (Vector3)(direction.normalized * (distance * JuiceSettings.SafeIntensity));
            if (offset.sqrMagnitude < 1e-6f) return;

            var target = cam.transform;
            DOTween.Sequence()
                .SetTarget(target)
                .Append(target.DOBlendableMoveBy(offset, outDuration).SetEase(Ease.OutQuad))
                .Append(target.DOBlendableMoveBy(-offset, backDuration).SetEase(Ease.InOutSine));
        }

        /// <summary>
        /// Zoom-in punch by <paramref name="amount"/> (0.05 = 5% closer, × Intensity, max 100%) in
        /// <paramref name="inDuration"/> seconds, back in <paramref name="outDuration"/>. Works on
        /// orthographic size or field of view. Ignored while a previous punch runs.
        /// </summary>
        public static void ZoomPunch(float amount, float inDuration = 0.06f, float outDuration = 0.35f)
        {
            var cam = SafeCamera();
            if (cam == null || (_zoomTween != null && _zoomTween.IsActive())) return;

            var factor = 1f - Mathf.Clamp01(amount * JuiceSettings.SafeIntensity);
            if (factor >= 1f) return;
            if (cam.orthographic)
            {
                var size = cam.orthographicSize;
                _zoomTween = DOTween.Sequence()
                    .SetTarget(cam)
                    .Append(cam.DOOrthoSize(size * factor, inDuration).SetEase(Ease.OutQuad))
                    .Append(cam.DOOrthoSize(size, outDuration).SetEase(Ease.InOutSine))
                    .OnKill(() => { if (cam != null) cam.orthographicSize = size; });
            }
            else
            {
                var fov = cam.fieldOfView;
                _zoomTween = DOTween.Sequence()
                    .SetTarget(cam)
                    .Append(cam.DOFieldOfView(fov * factor, inDuration).SetEase(Ease.OutQuad))
                    .Append(cam.DOFieldOfView(fov, outDuration).SetEase(Ease.InOutSine))
                    .OnKill(() => { if (cam != null) cam.fieldOfView = fov; });
            }
        }

        private static Camera SafeCamera()
        {
            try { return JuiceSettings.Camera(); }
            catch (Exception) { return UnityEngine.Camera.main; } // settings owner destroyed between levels
        }
    }
}
