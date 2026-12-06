using UnityEngine;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(Rigidbody2D), typeof(TargetHealth2D), typeof(Collider2D))]
    public sealed class MeleeEnemy2D : MonoBehaviour
    {
        [SerializeField] private PlayerHealth2D player;
        [SerializeField, Min(0f)] private float movementSpeed = 2f;
        [SerializeField, Min(0f)] private float detectionRange = 6f;
        [SerializeField, Min(0.1f)] private float attackRange = 1.35f;
        [SerializeField, Min(0.1f)] private float windupDuration = 0.5f;
        [SerializeField, Min(0.1f)] private float recoveryDuration = 1f;
        [SerializeField, Min(1)] private int damage = 3;
        private enum State { Chasing, WindingUp, Recovering }
        private State state;
        private float stateTimeLeft;
        private Rigidbody2D body;
        private TargetHealth2D health;
        private SpriteRenderer spriteRenderer;
        private Color originalColor;
        private EnemyNavigation2D navigation;
        private bool trackAcrossArena;
        public Vector2 Facing { get; private set; } = Vector2.down;
        public bool IsWindingUp => state == State.WindingUp;
        public bool IsRecovering => state == State.Recovering;
        public float BitePhase => state == State.WindingUp ? (1f - stateTimeLeft / windupDuration) * 0.5f :
            state == State.Recovering ? 0.5f + (1f - stateTimeLeft / recoveryDuration) * 0.5f : 0;

        public void SetPlayer(PlayerHealth2D target) => player = target;
        public void SetDamage(int amount) => damage = Mathf.Max(1, amount);
        internal void EnableArenaTracking() => trackAcrossArena = true;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            health = GetComponent<TargetHealth2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            originalColor = spriteRenderer.color;
        }

        private void Start() => navigation = new EnemyNavigation2D(GetComponent<Collider2D>());

        private void FixedUpdate()
        {
            body.linearVelocity = Vector2.zero;
            if (GameFlowUI.IsBlockingGameplay || player == null || player.IsDefeated || health.CurrentHealth <= 0) return;
            var offset = (Vector2)(player.transform.position - transform.position);
            var distance = offset.magnitude;
            if (state == State.WindingUp)
            {
                stateTimeLeft -= Time.fixedDeltaTime;
                if (stateTimeLeft > 0f) return;
                if (distance <= attackRange && Vector2.Dot(offset.normalized, Facing) >= 0.2f && CanReachPlayer()) player.TakeDamage(damage,GetComponent<TargetHealth2D>());
                GameFeedback.Play("attack");
                state = State.Recovering;
                stateTimeLeft = recoveryDuration;
                return;
            }
            if (state == State.Recovering)
            {
                stateTimeLeft -= Time.fixedDeltaTime;
                if (stateTimeLeft > 0f) return;
                state = State.Chasing;
            }
            if (!trackAcrossArena && distance > detectionRange) return;
            if (distance <= attackRange && CanReachPlayer())
            {
                if (offset.sqrMagnitude > 0.01f) Facing = offset.normalized;
                state = State.WindingUp;
                stateTimeLeft = windupDuration;
                return;
            }
            body.linearVelocity = navigation.Direction(body.position, player.transform.position) * movementSpeed;
            if (body.linearVelocity.sqrMagnitude > 0.01f) Facing = body.linearVelocity.normalized;
        }

        private bool CanReachPlayer()
        {
            foreach (var hit in Physics2D.LinecastAll(transform.position, player.transform.position))
            {
                if (hit.collider.isTrigger || hit.collider.transform.IsChildOf(transform) ||
                    hit.collider.transform.IsChildOf(player.transform)) continue;
                return false;
            }
            return true;
        }

        private void LateUpdate()
        {
            spriteRenderer.color = state == State.WindingUp && player != null && !player.IsDefeated ?
                new Color(1f, 0.65f, 0.1f) : originalColor;
            // A readable size pulse complements the warning color.
            spriteRenderer.size = state == State.WindingUp ? Vector2.one * 1.12f : Vector2.one;
        }

        private void OnDisable()
        {
            if (body != null) body.linearVelocity = Vector2.zero;
        }
    }
}


