using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// Feel backend for <see cref="JuicePresets"/>. Keeps a small pool of MMF_Player instances per preset
    /// prefab (under a "Juice Presets" object in the active scene, so they go away with the level and
    /// never hold destroyed targets across scenes), binds the target through the preset's
    /// MMF_ReferenceHolder, re-initializes and plays.
    ///
    /// Why re-initialize on every play: Feel caches each feedback's target and its starting value
    /// (initial scale/rotation) in Initialization. A pooled player reused on another card would otherwise
    /// animate the previous one, or snap the new one to the old card's scale.
    ///
    /// Compiled only with JUICE_FEEL (Feel is a paid asset imported by each game; none of its code is
    /// copied into this package).
    /// </summary>
    internal static class FeelPresetPlayer
    {
        // At most this many simultaneous plays of one preset; a further play steals the oldest instance.
        private const int MaxInstancesPerPreset = 4;

        private static readonly Dictionary<GameObject, List<MMF_Player>> Pools = new Dictionary<GameObject, List<MMF_Player>>();
        private static Transform _root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() => JuicePresets.Player = Play;

        private static bool Play(GameObject preset, Vector3 position, Transform target, float intensity)
        {
            if (preset.GetComponent<MMF_Player>() == null) return false;

            var player = Take(preset, target);
            if (player == null) return false;

            var holder = player.GetFeedbackOfType<MMF_ReferenceHolder>();
            if (holder != null) holder.GameObjectReference = target != null ? target.gameObject : null;

            // Re-acquire targets and re-read their starting values (see class comment).
            player.Initialization(true);
            player.PlayFeedbacks(position, intensity);
            return true;
        }

        /// <summary>
        /// A free instance of <paramref name="preset"/>. An instance still playing on the same target is
        /// stopped and restored first, so two quick plays on one card never stack into a drift.
        /// </summary>
        private static MMF_Player Take(GameObject preset, Transform target)
        {
            EnsureRoot();
            if (!Pools.TryGetValue(preset, out var pool))
            {
                pool = new List<MMF_Player>();
                Pools[preset] = pool;
            }
            pool.RemoveAll(p => p == null); // destroyed with a previous scene

            foreach (var p in pool)
            {
                var holder = p.GetFeedbackOfType<MMF_ReferenceHolder>();
                var sameTarget = target != null && holder != null && holder.GameObjectReference == target.gameObject;
                if (sameTarget && p.IsPlaying) { StopAndRestore(p); return p; }
            }
            foreach (var p in pool)
                if (!p.IsPlaying) return p;

            if (pool.Count >= MaxInstancesPerPreset)
            {
                var oldest = pool[0];
                pool.RemoveAt(0);
                pool.Add(oldest);
                StopAndRestore(oldest);
                return oldest;
            }

            var go = Object.Instantiate(preset, _root);
            go.name = preset.name;
            var player = go.GetComponent<MMF_Player>();
            // Played only from script: no auto play, initialized by Play() right before each play.
            player.InitializationMode = MMFeedbacks.InitializationModes.Script;
            player.AutoPlayOnStart = false;
            player.AutoPlayOnEnable = false;
            pool.Add(player);
            return player;
        }

        private static void StopAndRestore(MMF_Player player)
        {
            player.StopFeedbacks();
            player.RestoreInitialValues();
        }

        private static void EnsureRoot()
        {
            if (_root != null) return;
            Pools.Clear(); // the previous root (and its instances) went away with its scene
            var go = new GameObject("Juice Presets");
            SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
            _root = go.transform;
        }
    }
}
