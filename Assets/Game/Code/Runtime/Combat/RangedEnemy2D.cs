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
        [Header("Charged Burst")]
        [SerializeField, Min(0.2f)] private float windupDuration = 1f;
        [SerializeField, Min(1)] private int shotsPerBurst = 3;
        [SerializeField, Min(.01f)] private float burstInterval = .22f;
        [SerializeField, Min(0.2f)] private float recoveryDuration = 1.6f;
        [SerializeField, Min(1f)] private float projectileSpeed = 4.5f;
        [SerializeField, Min(1)] private int damage = 3;
        [Header("Aim Warning")]
        [SerializeField, Min(.001f)] private float warningWidth = .04f;
        [SerializeField, Range(0f, 1f)] private float warningOpacity = .45f;
        private Rigidbody2D body;
        private TargetHealth2D health;
        private SpriteRenderer visual;
        private EnemyNavigation2D navigation;
        private bool trackAcrossArena;
        private Color originalColor;
        private float timer;
        private enum AttackState { Chase, Charge, Burst, Recover }
        private AttackState state;
        private int shotsRemaining;
        private const float RecoilDuration = .10f;
        private float recoilRemaining;
        private Vector2 aim;
        private Vector2 shotOrigin;
        private RangedAimIndicator2D warning;
        public Vector2 Facing { get; private set; } = Vector2.down;
        public Vector2 LockedAim => aim;
        public bool IsWindingUp => state == AttackState.Charge;
        public bool IsBursting => state == AttackState.Burst;
        public bool IsRecovering => state == AttackState.Recover;
        internal int AttackFrame => recoilRemaining > 0f ? 3 : state switch
        {
            AttackState.Charge => Mathf.Clamp((int)((1f - timer / windupDuration) * 3f), 0, 2),
            AttackState.Burst => 2,
            AttackState.Recover => timer > recoveryDuration * .5f ? 4 : 5,
            _ => -1
        };
        private bool HasLiveTarget => player != null && player.isActiveAndEnabled && !player.IsDefeated;
        private bool IsAiming => IsWindingUp || IsBursting;
        public Vector2 Muzzle => TryGetComponent<RangedMonsterVisual2D>(out var drum) ? drum.Muzzle : (Vector2)transform.position;

        public void SetPlayer(PlayerHealth2D target) => player = target;
        public void SetDamage(int amount) => damage = Mathf.Max(1, amount);
        internal void EnableArenaTracking() => trackAcrossArena = true;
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
            warning = gameObject.AddComponent<RangedAimIndicator2D>();
            warning.Initialize(visual, preferredRange, warningWidth, warningOpacity);
        }

        private void FixedUpdate()
        {
            body.linearVelocity = Vector2.zero;
            if (!HasLiveTarget || health.CurrentHealth <= 0)
            {
                ResetAttack();
                return;
            }
            if (GameFlowUI.IsBlockingGameplay) return;

            float step = Time.fixedDeltaTime;
            recoilRemaining = Mathf.Max(0f, recoilRemaining - step);
            if (state != AttackState.Chase)
            {
                if (IsAiming) TrackShot();
                timer -= step;
                if (timer > .00001f) return;
                if (state == AttackState.Recover) ResetAttack();
                else FireShot(step);
                return;
            }

            var offset = (Vector2)(player.transform.position - transform.position);
            float distanceSquared = offset.sqrMagnitude;
            if (!trackAcrossArena && distanceSquared > detectionRange * detectionRange) return;
            if (distanceSquared <= preferredRange * preferredRange && EnemyNavigation2D.CanSee(transform, player))
            {
                TrackShot();
                state = AttackState.Charge;
                timer = windupDuration;
                shotsRemaining = Mathf.Max(1, shotsPerBurst);
            }
            else
            {
                body.linearVelocity = navigation.Direction(body.position, player.transform.position) * movementSpeed;
                if(body.linearVelocity.sqrMagnitude>0.01f)Facing=body.linearVelocity.normalized;
            }
        }

        private void FireShot(float step)
        {
            // TrackShot sampled this tick. Each projectile keeps the direction it receives here.
            EnemyProjectile2D.SpawnRanged(transform, player, shotOrigin, aim, projectileSpeed, damage);
            GameFeedback.Play("attack");
            recoilRemaining = RecoilDuration;
            if (--shotsRemaining > 0)
            {
                state = AttackState.Burst;
                // Keep sub-tick remainder so a configured interval does not drift across the burst.
                timer += Mathf.Max(step, burstInterval);
            }
            else
            {
                state = AttackState.Recover;
                timer = recoveryDuration;
            }
        }

        private void TrackShot()
        {
            Vector2 feet = transform.position;
            Vector2 offset = (Vector2)player.transform.position - feet;
            if (offset.sqrMagnitude > .0001f) Facing = offset.normalized;
            var footprint = player.GetComponent<Collider2D>();
            bool hasFootprint = footprint != null && footprint.enabled;
            Vector2 target = hasFootprint ? footprint.bounds.center : player.transform.position;
            Vector2 towardTarget = target - feet;
            Vector2 forward = towardTarget.sqrMagnitude > .0001f ? towardTarget.normalized : Facing;
            Vector2 muzzle = Muzzle;
            // Use the feet when the overhead nozzle has already passed the target or cover blocks access to it.
            bool useMuzzle = towardTarget.sqrMagnitude > .0001f && !(hasFootprint && footprint.OverlapPoint(feet)) &&
                             Vector2.Dot(target - muzzle, forward) > EnemyProjectile2D.Radius &&
                             !EnemyProjectile2D.MuzzleIsBlocked(transform, muzzle, out _);
            shotOrigin = useMuzzle ? muzzle : feet;
            Vector2 ray = target - shotOrigin;
            aim = ray.sqrMagnitude > .0001f ? ray.normalized : forward;
        }

        private void LateUpdate()
        {
            if (!HasLiveTarget) ResetAttack();
            visual.color = IsAiming ? new Color(1f, 0.65f, 0.1f) : originalColor;
            if (warning == null) return;
            if (IsAiming && !GameFlowUI.IsBlockingGameplay &&
                !EnemyProjectile2D.MuzzleIsBlocked(transform, shotOrigin, out _))
                warning.Show(shotOrigin, aim, preferredRange, visual.sortingOrder + 2);
            else warning.Hide();
        }

        private void ResetAttack()
        {
            state = AttackState.Chase;
            timer = 0f;
            shotsRemaining = 0;
            recoilRemaining = 0f;
        }

        private void OnDisable()
        {
            ResetAttack();
            if (body != null) body.linearVelocity = Vector2.zero;
            if (visual != null) visual.color = originalColor;
            if (warning != null) warning.Hide();
            if (Application.isPlaying) EnemyProjectile2D.CancelOwned(transform);
        }
    }
}
