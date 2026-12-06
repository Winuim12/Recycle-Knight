using UnityEngine;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(Rigidbody2D),typeof(TargetHealth2D),typeof(Collider2D))]
    public sealed class BossEnemy2D : MonoBehaviour
    {
        [SerializeField] private PlayerHealth2D player;
        [SerializeField] private float movementSpeed=1.3f;
        [Header("Moving Stomp")]
        [SerializeField, Min(.02f)] private float stompImpactInterval = .8f;
        [SerializeField, Min(.02f)] private float stompWarningDuration = .25f;
        [SerializeField, Min(0f)] private float stompMovementMultiplier = 1f;
        [SerializeField, Min(.01f)] private float stompRadius = 2f;
        [Header("Scrap Barrage")]
        [SerializeField, Min(.02f)] private float fanBarrageDuration = 5f;
        [SerializeField, Min(.02f)] private float fanVolleyInterval = .75f;
        [SerializeField, Range(0f, 180f)] private float fanSpread = 90f;
        [SerializeField, Min(1)] private int fanShotsPerVolley = 7;
        [Header("Fan Attack Visuals")]
        [SerializeField, Range(0f, 1f)] private float fanFillOpacity = .15f;
        [SerializeField, Range(0f, 1f)] private float fanBoundaryOpacity = .25f;
        [SerializeField] private Color fanProjectileOutlineColor = new Color(1f, .2f, .2f);
        [SerializeField, Range(1, 2)] private int fanProjectileOutlinePixels = 2;
        [SerializeField, Range(0f, 1f)] private float fanProjectileGlowOpacity = 0f;
        [Header("Attack Warning Visuals")]
        [SerializeField, Min(.001f)] private float warningStroke = .06f;
        [SerializeField, Range(0f, 1f)] private float slamWarningOpacity = .25f;
        [SerializeField, Range(0f, 1f)] private float directionalWarningOpacity = .40f;
        private enum State { Opening,Approaching,Warning,Barrage,Recovery,Transition,Channel }
        public const float WheelWarningDuration=1.5f, WheelChannelDuration=6f;
        public const float LaserPhaseHealthFraction=.5f;
        private const float StompImpactPoseDuration = .24f;
        private const float TimerEpsilon = .00001f;
        private const float FanProjectileSpeed = 4.5f;
        private const string BeamLoopCue = "boss-beam-loop";
        private State state;private Rigidbody2D body;private TargetHealth2D health;private Collider2D footprint;
        private BossBeam2D beams;private BossArena2D arena;
        private BossAttackWarning2D fanWarning;
        private Mesh[] fanProjectileOutlines;
        private BossAttackWarning2D slamWarning;
        private float timer,duration,approachTime,wheelCooldown,wheelAngle,channelTime;
        private bool enraged,phaseStarted,finished;
        private bool playerHazardsCleared;
        private float stompTimer, stompImpactPose;
        private bool stompWarningActive;
        private string attack="Slam";
        private Vector2 lockedAim,lockedCenter;
        private int initialHealth, fanVolleysFired;
        private BossReinforcements2D reinforcements;
        public bool IsEnraged=>enraged;
        public string StateName=>state.ToString();
        public string AttackKind=>attack;
        public StudentFacing Facing {get;private set;}=StudentFacing.Down;
        public float ActionPhase=>duration<=0?0:Mathf.Clamp01(1-timer/duration);
        internal int FanBarrageFrame => Mathf.Clamp(3 + (int)((duration - timer - (fanVolleysFired - 1) * FanInterval) * 8f), 3, 5);
        private float FanInterval => Mathf.Max(.02f, fanVolleyInterval);
        private float FanSeparation => fanShotsPerVolley > 1 ? fanSpread / (fanShotsPerVolley - 1) : 0f;
        internal int StompFrame => stompWarningActive
            ? Mathf.Clamp((int)((1f - stompTimer / stompWarningDuration) * 3f), 0, 2)
            : stompImpactPose > 0f ? Mathf.Clamp(6 - Mathf.CeilToInt(stompImpactPose * 3f / StompImpactPoseDuration), 3, 5) : -1;
        public Vector2 Muzzle=>footprint.bounds.center;
        public Vector2 LockedAim=>lockedAim;
        public void SetPlayer(PlayerHealth2D target)=>player=target;
        public void Configure(PlayerHealth2D target)=>SetPlayer(target);
        private void Awake()
        {
            body=GetComponent<Rigidbody2D>();body.gravityScale=0;body.freezeRotation=true;
            health=GetComponent<TargetHealth2D>();footprint=GetComponent<Collider2D>();health.Defeated+=OnDefeated;
            reinforcements=gameObject.AddComponent<BossReinforcements2D>();
        }
        private void Start()
        {
            initialHealth=health.MaximumHealth;arena=SceneReferences.Find<BossArena2D>();
            beams=GetComponent<BossBeam2D>();if(beams==null)beams=gameObject.AddComponent<BossBeam2D>();
            slamWarning=BossAttackWarning2D.Create(transform,"Slam impact warning",-1400);
            fanWarning = BossAttackWarning2D.Create(transform, "Scrap fan warning", -1400);
            var art = BossArt.Load();
            if (art != null)
                fanProjectileOutlines = ProjectileOutline.Build(art.ScrapProjectileFrames,
                    fanProjectileOutlinePixels, fanProjectileOutlineColor, fanProjectileGlowOpacity);
            Enter(State.Opening,1.5f);
            GameFeedback.Notify("Scrap Overlord: dodge marked attacks, then strike during recovery.");GameFeedback.Play("boss");
        }
        private void Enter(State next,float seconds){state=next;timer=duration=seconds;body.linearVelocity=Vector2.zero;ClearStomp();HideFanWarnings();}
        private void FixedUpdate()=>Tick(Time.fixedDeltaTime);
        public void Tick(float delta)
        {
            body.linearVelocity=Vector2.zero;
            if(finished)return;
            if (!HasLivePlayer())
            {
                ClearPlayerHazards();
                return;
            }
            playerHazardsCleared = false;
            if(health.CurrentHealth<=0){CancelHazards();return;}
            if(GameFlowUI.IsBlockingGameplay||delta<=0)return;
            reinforcements.Tick(health,player,arena!=null?arena.Bounds:new Rect(-12,-12,24,24));
            if(!enraged&&health.CurrentHealth<=initialHealth*LaserPhaseHealthFraction){enraged=true;GameFeedback.Notify("Phase 2: five-spoke toxic wheel unlocked!");}
            wheelCooldown=Mathf.Max(0,wheelCooldown-delta);timer-=delta;
            if(state==State.Warning)
            {
                if (attack == "Wheel")
                {
                    beams.Tick(delta, false, wheelAngle);
                    if (timer <= 0f)
                    {
                        channelTime = 0f;
                        Enter(State.Channel, WheelChannelDuration);
                        beams.Tick(delta, true, wheelAngle);
                        GameFeedback.StartLoop(BeamLoopCue);
                    }
                    return;
                }
                if (timer > TimerEpsilon)
                {
                    UpdateFanWarning();
                    return;
                }
                fanVolleysFired = 0;
                Enter(State.Barrage, fanBarrageDuration);
                TickBarrage();
                return;
            }
            if (state == State.Barrage)
            {
                TickBarrage();
                return;
            }
            if(state==State.Channel)
            {
                channelTime=Mathf.Min(WheelChannelDuration,channelTime+delta);
                beams.Tick(delta,true,wheelAngle+channelTime*(60f/WheelChannelDuration));
                if(timer<=0){beams.Stop();GameFeedback.StopLoop(BeamLoopCue);wheelCooldown=10;Enter(State.Recovery,2);}return;
            }
            if (state == State.Opening || state == State.Recovery)
            {
                if (timer > 0f) return;
                approachTime = 0f;
                Enter(State.Approaching, 0f);
                // Resume pursuit now. The elapsed step still belongs to the stationary state.
                delta = 0f;
            }
            if(!phaseStarted&&enraged)
            {phaseStarted=true;EnemyProjectile2D.CancelOwned(transform);Enter(State.Transition,1.2f);GameFeedback.Play("boss");return;}
            if(state==State.Transition){if(timer<=0)BeginWarning("Wheel");return;}
            if(enraged&&wheelCooldown<=0){EnemyProjectile2D.CancelOwned(transform);BeginWarning("Wheel");return;}
            approachTime += delta;
            if (approachTime >= 3f) { BeginWarning("Fan"); return; }
            var target = player.GetComponent<Collider2D>();
            Vector2 center = Muzzle;
            Move((Vector2)target.bounds.center - center);
            TickStomp(delta, target, center);
            if (player.IsDefeated) body.linearVelocity = Vector2.zero;
        }

        private void Move(Vector2 offset)
        {if(offset.sqrMagnitude<0.001f)return;body.linearVelocity=offset.normalized*(movementSpeed*stompMovementMultiplier);Facing=StudentAnimationFrames.ResolveFacing(offset);}

        private void TickStomp(float delta, Collider2D target, Vector2 center)
        {
            stompImpactPose = Mathf.Max(0f, stompImpactPose - delta);
            stompTimer -= delta;
            if (stompWarningActive)
            {
                if (stompTimer > TimerEpsilon) return;
                stompWarningActive = false;
                stompTimer += Mathf.Max(stompImpactInterval, stompWarningDuration);
                stompImpactPose = StompImpactPoseDuration;
                slamWarning.Hide();
                GameFeedback.Play("boss-stomp");
                BossEffect2D.SpawnStomp(center, stompRadius);
                if (Vector2.Distance(target.ClosestPoint(center), center) <= stompRadius)
                    player.TakeDamage(10, health);
                return;
            }

            stompTimer = Mathf.Max(0f, stompTimer);
            if (stompTimer > stompWarningDuration + delta - TimerEpsilon) return;
            // Quantize the warning to the physics step without shortening the first warning.
            stompTimer = Mathf.Max(stompTimer, stompWarningDuration);
            stompWarningActive = true;
            attack = "Slam";
            slamWarning.Slam(center, stompRadius, warningStroke, slamWarningOpacity);
        }

        private void LateUpdate()
        {
            // Defeat can halt physics before another fixed tick runs.
            if (!finished && !HasLivePlayer()) ClearPlayerHazards();
        }

        private bool HasLivePlayer() => player != null && !player.IsDefeated;

        private void ClearPlayerHazards()
        {
            if (playerHazardsCleared) return;
            playerHazardsCleared = true;
            CancelHazards();
            reinforcements.Clear();
        }

        private void ClearStomp()
        {
            stompWarningActive = false;
            stompTimer = stompImpactPose = 0f;
            slamWarning?.Hide();
        }
        private void BeginWarning(string kind)
        {
            attack=kind;
            AimAtPlayer();
            Enter(State.Warning,kind=="Fan"?1f:WheelWarningDuration);
            if(kind=="Wheel")
            {GameFeedback.Play("boss-charge");wheelAngle=Mathf.Atan2(lockedAim.y,lockedAim.x)*Mathf.Rad2Deg;beams.Begin(player,arena!=null?arena.Bounds:new Rect(-12,-12,24,24),lockedCenter,wheelAngle,warningStroke,directionalWarningOpacity);}
            else ShowFanWarnings();
        }

        private void AimAtPlayer()
        {
            lockedCenter = Muzzle;
            var offset = (Vector2)player.GetComponent<Collider2D>().bounds.center - lockedCenter;
            lockedAim = offset.sqrMagnitude > .001f ? offset.normalized : Vector2.down;
            Facing = StudentAnimationFrames.ResolveFacing(lockedAim);
        }

        private void UpdateFanWarning()
        {
            AimAtPlayer();
            ShowFanWarnings();
        }

        private void TickBarrage()
        {
            AimAtPlayer();
            float elapsed = duration - timer;
            float interval = FanInterval;
            float due = fanVolleysFired * interval;
            while (due < duration - TimerEpsilon && due <= elapsed + TimerEpsilon)
            {
                GameFeedback.Play("boss-volley-" + fanVolleysFired % 3);
                for (int i = 0; i < fanShotsPerVolley; i++)
                    EnemyProjectile2D.SpawnFan(transform, player,
                        FanDirection(lockedAim, i, fanShotsPerVolley, FanSeparation),
                        FanProjectileSpeed, 10, fanProjectileOutlines);
                due = ++fanVolleysFired * interval;
            }

            if (timer <= TimerEpsilon) Enter(State.Recovery, 1.6f);
            else if (due < duration - TimerEpsilon) ShowFanWarnings();
            else HideFanWarnings();
        }

        private static Vector2 FanDirection(Vector2 aim, int shot, int count, float separation) =>
            Quaternion.Euler(0f, 0f, (shot - (count - 1) * .5f) * separation) * aim;

        private void ShowFanWarnings()
        {
            var bounds = arena != null ? arena.Bounds : new Rect(-12, -12, 24, 24);
            fanWarning?.Fan(lockedCenter, lockedAim, bounds, FanSeparation * (fanShotsPerVolley - 1),
                FanProjectileSpeed * EnemyProjectile2D.Lifetime, warningStroke, fanFillOpacity, fanBoundaryOpacity);
        }
        private void HideFanWarnings() => fanWarning?.Hide();
        private void CancelHazards(){beams?.Stop();GameFeedback.StopLoop(BeamLoopCue);ClearStomp();HideFanWarnings();EnemyProjectile2D.CancelOwned(transform);body.linearVelocity=Vector2.zero;}
        private void OnDefeated(TargetHealth2D target)
        {
            if(finished)return;finished=true;CancelHazards();reinforcements.Clear();arena?.SetRestoration(1);
            BossEffect2D.Spawn(transform.position,5,Facing);PrototypeRunState.GetOrCreate().CompleteBoss();
            GameFeedback.Play("victory");GameFeedback.Notify("The Overlord is defeated. The neighborhood is safe!");
        }
        private void OnDisable(){if(body!=null)CancelHazards();reinforcements?.Clear();}
        private void OnDestroy()
        {
            if (health != null) health.Defeated -= OnDefeated;
            if (fanProjectileOutlines == null) return;
            foreach (var outline in fanProjectileOutlines) Destroy(outline);
        }
        // Boss HP is presented by the shared compact GameStatusHUD.
    }
}
