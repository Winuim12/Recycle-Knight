using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Short shove away from the attacker. Runs after the enemy AI so it overrides that step's movement.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyKnockback2D : MonoBehaviour
    {
        private const float Duration = .16f, Speed = 5.5f;   // about 0.45 units
        private Rigidbody2D body;
        private Vector2 direction;
        private float until = -1f;
        public bool IsActive => Time.time < until;
        private void Awake() => body = GetComponent<Rigidbody2D>();
        public void Push(Vector2 away)
        {
            if (away.sqrMagnitude < .0001f) return;
            direction = away.normalized;
            until = Time.time + Duration;
        }
        private void FixedUpdate()
        {
            if (!IsActive) return;
            if (GameFlowUI.IsBlockingGameplay) { until = -1f; return; }
            body.linearVelocity = direction * Speed * Mathf.Clamp01((until - Time.time) / Duration);
        }
        private void OnDisable() => until = -1f;
    }
}
