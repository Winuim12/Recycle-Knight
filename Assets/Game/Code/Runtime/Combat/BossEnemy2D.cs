using UnityEngine;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(Rigidbody2D),typeof(TargetHealth2D),typeof(Collider2D))]
    public sealed class BossEnemy2D : MonoBehaviour
    {
        [SerializeField] private PlayerHealth2D player;
        [SerializeField] private float movementSpeed=1.3f;
        private enum State { Opening,Approaching,Warning,Recovery,Transition,Channel }
        public const float WheelWarningDuration=1.5f, WheelChannelDuration=6f;
        public const float SlamRadius=3f,FanSpreadDegrees=16f;
        private State state;private Rigidbody2D body;private TargetHealth2D health;private Collider2D footprint;
        private BossBeam2D beams;private BossArena2D arena;
        private readonly BossAttackWarning2D[] markers=new BossAttackWarning2D[5];
        private BossAttackWarning2D slamWarning;
        private float timer,duration,approachTime,wheelCooldown,wheelAngle,channelTime;
        private bool enraged,phaseStarted,nextFan,finished;
        private string attack="Slam";
        private Vector2 lockedAim,lockedCenter;
        private int initialHealth,lockedFanCount=3;
        private BossReinforcements2D reinforcements;
        public bool IsEnraged=>enraged;
        public string StateName=>state.ToString();
        public string AttackKind=>attack;
        public StudentFacing Facing {get;private set;}=StudentFacing.Down;
        public float ActionPhase=>duration<=0?0:Mathf.Clamp01(1-timer/duration);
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
            for(int i=0;i<5;i++)markers[i]=BossAttackWarning2D.Create(transform,"Scrap flight warning "+i,-1400);
            Enter(State.Opening,1.5f);
            GameFeedback.Notify("Scrap Overlord: dodge marked attacks, then strike during recovery.");GameFeedback.Play("boss");
        }
        private void Enter(State next,float seconds){state=next;timer=duration=seconds;body.linearVelocity=Vector2.zero;HideMarkers();}
        private void FixedUpdate()=>Tick(Time.fixedDeltaTime);
        public void Tick(float delta)
        {
            body.linearVelocity=Vector2.zero;
            if(finished)return;
            if(player==null||player.IsDefeated||health.CurrentHealth<=0){CancelHazards();return;}
            if(GameFlowUI.IsBlockingGameplay||delta<=0)return;
            reinforcements.Tick(health,player,arena!=null?arena.Bounds:new Rect(-12,-12,24,24));
            if(!enraged&&health.CurrentHealth*2<=initialHealth){enraged=true;GameFeedback.Notify("Phase 2: five-spoke toxic wheel unlocked!");}
            wheelCooldown=Mathf.Max(0,wheelCooldown-delta);timer-=delta;
            if(state==State.Opening){if(timer<=0)Enter(State.Approaching,0);return;}
            if(state==State.Warning)
            {
                ShowMarkers();if(attack=="Wheel")beams.Tick(delta,false,wheelAngle);
                if(timer>0)return;
                if(attack=="Wheel"){channelTime=0;Enter(State.Channel,WheelChannelDuration);beams.Tick(delta,true,wheelAngle);return;}
                ResolveAttack();Enter(State.Recovery,attack=="Slam"?1.4f:1.6f);return;
            }
            if(state==State.Channel)
            {
                channelTime=Mathf.Min(WheelChannelDuration,channelTime+delta);
                beams.Tick(delta,true,wheelAngle+channelTime*(60f/WheelChannelDuration));
                if(timer<=0){beams.Stop();wheelCooldown=10;Enter(State.Recovery,2);}return;
            }
            if(state==State.Recovery){if(timer<=0){approachTime=0;Enter(State.Approaching,0);}return;}
            if(!phaseStarted&&enraged)
            {phaseStarted=true;EnemyProjectile2D.CancelOwned(transform);Enter(State.Transition,1.2f);GameFeedback.Play("boss");return;}
            if(state==State.Transition){if(timer<=0)BeginWarning("Wheel");return;}
            if(enraged&&wheelCooldown<=0){EnemyProjectile2D.CancelOwned(transform);BeginWarning("Wheel");return;}
            approachTime+=delta;var offset=(Vector2)player.GetComponent<Collider2D>().bounds.center-Muzzle;
            if(nextFan||approachTime>=3){BeginWarning("Fan");return;}
            if(offset.magnitude<=2.5f){BeginWarning("Slam");return;}Move(offset);
        }
        private void Move(Vector2 offset)
        {if(offset.sqrMagnitude<0.001f)return;body.linearVelocity=offset.normalized*movementSpeed;Facing=StudentAnimationFrames.ResolveFacing(offset);}
        private void BeginWarning(string kind)
        {
            attack=kind;lockedFanCount=enraged?5:3;lockedCenter=Muzzle;var offset=(Vector2)player.GetComponent<Collider2D>().bounds.center-lockedCenter;
            lockedAim=offset.sqrMagnitude>0.001f?offset.normalized:Vector2.down;Facing=StudentAnimationFrames.ResolveFacing(lockedAim);
            Enter(State.Warning,kind=="Slam"?1.1f:kind=="Fan"?1f:WheelWarningDuration);
            if(kind=="Wheel")
            {wheelAngle=Mathf.Atan2(lockedAim.y,lockedAim.x)*Mathf.Rad2Deg;beams.Begin(player,arena!=null?arena.Bounds:new Rect(-12,-12,24,24),lockedCenter,wheelAngle);}
            ShowMarkers();
        }
        private void ResolveAttack()
        {
            GameFeedback.Play("attack");
            if(attack=="Slam")
            {
                BossEffect2D.Spawn(lockedCenter,0);var target=player.GetComponent<Collider2D>();
                if(Vector2.Distance(target.ClosestPoint(lockedCenter),lockedCenter)<=SlamRadius)player.TakeDamage(10,GetComponent<TargetHealth2D>());nextFan=true;
            }
            else
            {
                int count=lockedFanCount;
                for(int i=0;i<count;i++)EnemyProjectile2D.Spawn(transform,player,Quaternion.Euler(0,0,(i-(count-1)*0.5f)*FanSpreadDegrees)*lockedAim,4.5f,10,Color.white);
                nextFan=false;
            }
        }
        private void ShowMarkers()
        {
            if(attack=="Wheel")return;
            if(attack=="Slam")
            {
                slamWarning?.Slam(lockedCenter,SlamRadius,ActionPhase);
                foreach(var marker in markers)marker?.Hide();
            }
            else
            {
                slamWarning?.Hide();
                for(int i=0;i<markers.Length;i++)
                {
                    if(i>=lockedFanCount){markers[i]?.Hide();continue;}
                    var direction=(Vector2)(Quaternion.Euler(0,0,(i-(lockedFanCount-1)*.5f)*FanSpreadDegrees)*lockedAim);
                    var end=BossBeam2D.RayEnd(arena!=null?arena.Bounds:new Rect(-12,-12,24,24),lockedCenter,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
                    markers[i]?.Lane(lockedCenter,end,EnemyProjectile2D.Radius*2f,ActionPhase,false);
                }
            }
        }
        private void HideMarkers(){slamWarning?.Hide();foreach(var marker in markers)marker?.Hide();}
        private void CancelHazards(){beams?.Stop();HideMarkers();EnemyProjectile2D.CancelOwned(transform);body.linearVelocity=Vector2.zero;}
        private void OnDefeated(TargetHealth2D target)
        {
            if(finished)return;finished=true;CancelHazards();reinforcements.Clear();arena?.SetRestoration(1);
            BossEffect2D.Spawn(transform.position,5,Facing);PrototypeRunState.GetOrCreate().CompleteBoss();
            GameFeedback.Play("victory");GameFeedback.Notify("The Overlord is defeated. The neighborhood is safe!");
        }
        private void OnDisable(){if(body!=null)CancelHazards();reinforcements?.Clear();}
        private void OnDestroy(){if(health!=null)health.Defeated-=OnDefeated;}
        // Boss HP is presented by the shared compact GameStatusHUD.
    }
}
