using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// Pitch ladder for streaks/combos: each step raises a sound a little, so a long streak "climbs".
    /// Feed the returned multiplier to your audio call (e.g. MasterAudio.PlaySound(group, 1f, pitch)).
    /// </summary>
    public static class JuicePitch
    {
        /// <summary>
        /// Pitch multiplier for step <paramref name="step"/> (1 = first hit, pitch 1). Each step adds
        /// <paramref name="semitonesPerStep"/>, up to <paramref name="maxSteps"/> steps; e.g. 0.75 x 15
        /// = 11.25 semitones, almost an octave (pitch 1.91), reached at step 16.
        /// </summary>
        public static float Ladder(int step, float semitonesPerStep = 0.75f, int maxSteps = 15)
        {
            var steps = Mathf.Clamp(step - 1, 0, maxSteps);
            return Mathf.Pow(2f, steps * semitonesPerStep / 12f);
        }
    }
}
