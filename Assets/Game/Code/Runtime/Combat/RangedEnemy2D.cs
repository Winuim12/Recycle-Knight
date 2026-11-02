using UnityEngine;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(Rigidbody2D), typeof(TargetHealth2D), typeof(Collider2D))]
    public sealed class RangedEnemy2D : MonoBehaviour
    {
        [SerializeField] private PlayerHealth2D player;
        [SerializeField, Min(0f)] private float movementSpeed = 1.6f;
        [SerializeField, Min(1f)] private float detectionRange = 9f;
        [SerializeField, Min(1f)] private float preferredRange = 5.5f;
        [SerializeField, Min(0f)] private float minimumFiringRange = 1.3f;
        [SerializeField, Min(0.2f)] private float windupDuration = 0.85f;
        [SerializeField, Min(0.2f)] private float recoveryDuration = 1.6f;
        [SerializeField, Min(1f)] private float projectileSpeed = 4.5f;
        [SerializeField, Min(1)] private int damage = 3;
        private Rigidbody2D body;
        private TargetHealth2D health;
        private SpriteRenderer visual;
        private EnemyNavigation2D navigation;
        private Color originalColor;
        private float timer;
        private int state; // 0 approach, 1 warning, 2 recovery
        private Vector2 aim;
        private RangedAimIndicator2D warning;
        public Vector2 Facing { get; private set; } = Vector2.down;
        public Vector2 LockedAim => aim;
        public bool IsWindingUp => state == 1;
        public bool IsRecovering => state == 2;
        public float ShootPhase => state == 1 ? (1f-timer/windupDuration)*0.5f : state==2 ? 0.5f+(1f-timer/recoveryDuration)*0.5f : 0f;
        public Vector2 Muzzle => GetComponent<RangedMonsterVisual2D>() != null ? GetComponent<RangedMonsterVisual2D>().Muzzle : (Vector2)transform.position;

        public void SetPlayer(PlayerHealth2D target) => player = target;
        public void SetDamage(int amount) => damage = Mathf.Max(1, amount);
        public void Configure(PlayerHealth2D target) => SetPlayer(target);

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            health = GetComponent<TargetHealth2D>();
            visual = GetComponent<SpriteRenderer>();
            originalColor = visual.color;
        }

        private void Start()
        {
            navigation = new EnemyNavigation2D(GetComponent<Collider2D>());
            warning = gameObject.AddComponent<RangedAimIndicator2D>();warning.Initialize(visual);
        }

        internal static LineRenderer CreateWarning(Transform owner, SpriteRenderer source, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(owner, false);
            var line = child.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = line.endWidth = 0.07f;
            line.sharedMaterial = source.sharedMaterial;
            line.startColor = line.endColor = new Color(1f, 0.65f, 0.1f, 0.8f);
            line.sortingLayerID = source.sortingLayerID;
            line.sortingOrder = source.sortingOrder + 1;
            line.enabled = false;
            return line;
        }

        private void FixedUpdate()
        {
            body.linearVelocity = Vector2.zero;
            if (GameFlowUI.IsBlockingGameplay || player == null || player.IsDefeated || health.CurrentHealth <= 0) return;
            var offset = (Vector2)(player.transform.position - transform.position);
            if (state != 0)
            {
                timer -= Time.fixedDeltaTime;
                if (timer > 0f) return;
                if (state == 1)
                {
                    EnemyProjectile2D.Spawn(transform, player, aim, projectileSpeed, damage, new Color(1f, 0.5f, 0.15f));
                    GameFeedback.Play("attack");
                    state = 2;
                    timer = recoveryDuration;
                }
                else state = 0;
                return;
            }
            if (offset.magnitude > detectionRange) return;
            // The overhead upper nozzle is above the feet origin. Do not aim back
            // through the drum at a player who has already closed into melee range.
            if (offset.magnitude < minimumFiringRange) return;
            if (offset.magnitude <= preferredRange && EnemyNavigation2D.CanSee(transform, player))
            {
                Facing = offset.normalized;
                aim = ((Vector2)player.transform.position - Muzzle).normalized;
                state = 1;
                timer = windupDuration;
            }
            else
            {
                body.linearVelocity = navigation.Direction(body.position, player.transform.position) * movementSpeed;
                if(body.linearVelocity.sqrMagnitude>0.01f)Facing=body.linearVelocity.normalized;
            }
        }

        private void LateUpdate()
        {
            visual.color = state == 1 ? new Color(1f, 0.65f, 0.1f) : originalColor;
            if (warning == null) return;
            if(state == 1 && player != null && !player.IsDefeated && !GameFlowUI.IsBlockingGameplay)
                warning.Show(Muzzle,aim,preferredRange,visual.sortingOrder+2);
            else warning.Hide();
        }

        private void OnDisable()
        {
            if (body != null) body.linearVelocity = Vector2.zero;
            if (warning != null) warning.Hide();
        }
    }
}
