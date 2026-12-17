using DG.Tweening;
using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// UI/world "bumps" that play nicely with other animations on the same transform. A plain DOKill
    /// would also cut a move or flip that is running there; these only replace an earlier punch of
    /// their own (tracked by a per-transform tween id).
    /// </summary>
    public static class JuiceTween
    {
        // Mixed into the transform hash so Juice ids never collide with ids the game sets itself.
        private const int IdSalt = 0x51A7;

        /// <summary>
        /// Scale punch of <paramref name="amount"/> (0.1 = 10% bigger) over <paramref name="duration"/>
        /// seconds. <paramref name="unscaledTime"/>: keep full speed during hit-stop/slow motion (HUD).
        /// </summary>
        public static Tween Punch(Transform target, float amount, float duration = 0.3f, bool unscaledTime = false)
        {
            if (target == null) return null;
            var id = target.GetHashCode() ^ IdSalt;
            DOTween.Kill(id, true);
            return target.DOPunchScale(Vector3.one * (amount * Mathf.Min(1f, JuiceSettings.SafeIntensity)), duration, 6, 0.6f)
                .SetId(id).SetUpdate(unscaledTime);
        }

        /// <summary>HUD counter bump when points/coins land on it: short, unscaled.</summary>
        public static Tween Bump(Transform hudLabel, float amount = 0.2f) => Punch(hudLabel, amount, 0.25f, true);
    }
}
