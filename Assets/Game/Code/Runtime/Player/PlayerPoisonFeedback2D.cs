using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Tints every player sprite a pulsing toxic green while acid is hurting the player.
    // Runs after the rig/animation so it multiplies whatever colour they chose this frame.
    [DefaultExecutionOrder(2000)]
    public sealed class PlayerPoisonFeedback2D : MonoBehaviour
    {
        private static readonly Color Toxic = new Color(.42f, 1f, .32f);
        private PlayerAcidExposure2D exposure;
        private PlayerHealth2D health;
        private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        private readonly Dictionary<SpriteRenderer, (Color written, Color original)> tinted = new Dictionary<SpriteRenderer, (Color, Color)>();
        private float strength, refreshAt;
        private void Awake() { exposure = GetComponent<PlayerAcidExposure2D>(); health = GetComponent<PlayerHealth2D>(); }
        private void LateUpdate()
        {
            bool poisoned = exposure != null && exposure.IsPoisoned && health != null && !health.IsDefeated;
            strength = Mathf.MoveTowards(strength, poisoned ? 1f : 0f, Time.deltaTime * (poisoned ? 6f : 2.5f));
            if (strength <= 0f && tinted.Count == 0) return;
            if (Time.unscaledTime >= refreshAt) { refreshAt = Time.unscaledTime + .5f; GetComponentsInChildren(true, renderers); }
            // Breathing pulse plus a bright spike right after each poison tick.
            float spike = health != null && health.LastHurtHazard && Time.time - health.LastHurtTime < .25f ? .35f : 0f;
            float amount = Mathf.Clamp01(strength * (.55f + .2f * Mathf.Sin(Time.time * 9f) + spike));
            foreach (var r in renderers)
            {
                if (r == null) continue;
                Color current = r.color;
                Color original = tinted.TryGetValue(r, out var last) && current == last.written ? last.original : current;
                if (amount <= .001f) { if (tinted.ContainsKey(r)) r.color = original; continue; }
                var color = new Color(original.r * Mathf.Lerp(1f, Toxic.r, amount), original.g * Mathf.Lerp(1f, Toxic.g, amount),
                    original.b * Mathf.Lerp(1f, Toxic.b, amount), original.a);
                r.color = color;
                tinted[r] = (color, original);
            }
            if (amount <= .001f) tinted.Clear();
        }
        private void OnDisable()
        {
            foreach (var pair in tinted) if (pair.Key != null && pair.Key.color == pair.Value.written) pair.Key.color = pair.Value.original;
            tinted.Clear(); strength = 0f;
        }
    }
}
