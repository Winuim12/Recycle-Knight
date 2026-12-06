using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-940)]
    public sealed class QuestOneHome2D : MonoBehaviour
    {
        internal static QuestOneHome2D Active;
        private PrototypeRunState state;private QuestOneArt art;
        private PlayerMovement2D player;private StationGuideNPC2D an;
        private HomeBusStop2D stop;
        private GameObject companion;private ModularStudentRig2D companionRig;
        private readonly List<Vector3> trail=new List<Vector3>();
        private bool arrivalRunning;private Rigidbody2D playerBody;private bool oldSimulation;
        private readonly Dictionary<Renderer,bool> visibility=new Dictionary<Renderer,bool>();
        private Transform arrivingBus;private Vector3 busParked;
        private bool arrivedNormally;
        private CameraFollow2D follow;private Transform previousTarget;private GameObject cameraAnchor;
        private Vector3 parkedFriend;
        private QuestTwoHome2D recyclingQuest;
        private QuestThreeHome2D specialistQuest;
        internal PlayerMovement2D Player=>player;
        internal StationGuideNPC2D An=>an;
        internal HomeBusStop2D Bus=>stop;
        internal Vector3 RecyclingPosition {get;private set;}
        public string CurrentObjective=>specialistQuest!=null&&specialistQuest.Eligible?specialistQuest.CurrentObjective:
            recyclingQuest!=null&&recyclingQuest.Eligible?recyclingQuest.CurrentObjective:
            arrivalRunning?"Arriving at HCMUT…":!state.Guidance.briefed?"Talk to An at the park.":state.Guidance.map1Runs==0?"Take the bus to Map 1.":"Quest 1 complete. Recycling is now available.";
        public bool CanTalk=>!arrivalRunning&&!state.Guidance.briefed&&player!=null&&an!=null&&Vector2.Distance(player.transform.position,an.transform.position)<1.7f;
        private void Awake(){Active=this;state=PrototypeRunState.GetOrCreate();art=QuestOneArt.Load();}
        private IEnumerator Start()
        {
            player=SceneReferences.Find<PlayerMovement2D>();stop=SceneReferences.Find<HomeBusStop2D>();
            foreach(var guide in FindObjectsByType<StationGuideNPC2D>())if(guide.role==StationGuideNPC2D.GuideRole.Recycling)an=guide;
            if(player==null||an==null||stop==null)yield break;
            RecyclingPosition=an.transform.position;
            if(an.GetComponent<AnWalkingAnimation2D>()==null)an.gameObject.AddComponent<AnWalkingAnimation2D>();
            var friend=GameObject.Find("Student Friend");if(friend!=null)friend.SetActive(false);
            // Keep the authored recycling position for the subsequent Quest2 relocation.
            var centre=CampusTerrainLayout.Park.center;
            Vector3 park=CampusTerrainLayout.Point(centre.x,centre.y);
            Physics2D.SyncTransforms();
            var parkRoute=new GuideRoute2D(an.transform,player.transform);
            an.transform.position=parkRoute.FindFree(park,out var safePark)?safePark:FreePoint(park);an.SetFacing(StudentFacing.Down);
            Physics2D.SyncTransforms();
            parkedFriend=FreePoint(an.transform.position+Vector3.right*.85f);
            if(state.Guidance.recyclingQuestStep>=2)an.transform.position=FreePoint(RecyclingPosition);
            CreateCompanion();
            if(!state.Guidance.arrived)yield return Arrival();
            else
            {
                if(!state.Guidance.companionParked){player.transform.position=stop.transform.position;SyncPlayer();}
                companion.transform.position=state.Guidance.companionParked?parkedFriend:player.transform.position+Vector3.down*.7f;
            }
            trail.Add(companion.transform.position);
            recyclingQuest=gameObject.AddComponent<QuestTwoHome2D>();recyclingQuest.Initialize(this);
            specialistQuest=gameObject.AddComponent<QuestThreeHome2D>();specialistQuest.Initialize(this,recyclingQuest);
            gameObject.AddComponent<QuestFourHome2D>().Initialize(this);
            gameObject.AddComponent<QuestFiveHome2D>().Initialize(this);
            gameObject.AddComponent<QuestSixHome2D>().Initialize(this);
            gameObject.AddComponent<QuestSevenHome2D>().Initialize(this);
            gameObject.AddComponent<QuestEightHome2D>().Initialize(this);
        }
        private bool Clear(Vector2 position)
        {
            foreach(var c in Physics2D.OverlapCircleAll(position,.15f))
                if(!c.isTrigger&&!c.transform.IsChildOf(player.transform)&&!c.transform.IsChildOf(an.transform))return false;
            return true;
        }
        internal Vector3 FreePoint(Vector3 near)
        {
            if(Clear(near))return near;
            for(int ring=1;ring<12;ring++)for(int i=0;i<16;i++)
            {var p=near+new Vector3(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*ring*.2f;if(Clear(p))return p;}
            return near;
        }
        private void CreateCompanion()
        {
            companion=new GameObject("Unselected student companion — visual only");
            var sr=companion.AddComponent<SpriteRenderer>();var source=player.GetComponent<SpriteRenderer>();
            sr.sprite=source.sprite;sr.sharedMaterial=source.sharedMaterial;sr.sortingLayerID=source.sortingLayerID;
            companion.AddComponent<PrototypeVisuals2D>();companionRig=companion.AddComponent<ModularStudentRig2D>();
            companion.transform.localScale=player.transform.lossyScale;
            companionRig.characterOverride=state.FemalePlayer?0:1;companionRig.previewFreeHands=true;
            companionRig.previewAction=ModularStudentRig2D.PreviewAction.Idle;companionRig.previewFacing=StudentFacing.Down;
        }
        private void SetBus(bool shown)
        {if(arrivingBus!=null)foreach(var r in arrivingBus.GetComponentsInChildren<Renderer>(true))r.enabled=shown;}
        private void SyncPlayer()
        {var b=player.GetComponent<Rigidbody2D>();if(b!=null){b.position=player.transform.position;b.linearVelocity=Vector2.zero;}}
        private IEnumerator Arrival()
        {
            var journey=stop.GetComponent<HomeBusJourney2D>();
            if(journey==null||journey.busRoot==null){state.Guidance.arrived=true;state.Save();yield break;}
            arrivalRunning=QuestOneController.CinematicActive=true;
            arrivingBus=journey.busRoot;busParked=arrivingBus.position;
            playerBody=player.GetComponent<Rigidbody2D>();oldSimulation=playerBody.simulated;playerBody.simulated=false;
            player.ActionLocked=true;
            foreach(var r in player.GetComponentsInChildren<Renderer>(true)){visibility[r]=r.enabled;r.enabled=false;}
            companion.SetActive(false);
            follow=Camera.main!=null?Camera.main.GetComponent<CameraFollow2D>():null;
            if(follow!=null){previousTarget=follow.Target;cameraAnchor=new GameObject("Arrival camera target");cameraAnchor.transform.position=busParked+Vector3.up;follow.SetTarget(cameraAnchor.transform);}
            var from=new Vector3(journey.roadBottom.x,journey.roadBottom.y,busParked.z);arrivingBus.position=from;SetBus(true);
            yield return Drive(from,busParked,Mathf.Max(.3f,journey.arrivalDuration));
            Bounds busBounds=new Bounds(busParked,Vector3.one);
            foreach(var r in arrivingBus.GetComponentsInChildren<SpriteRenderer>())if(r.enabled){busBounds=r.bounds;break;}
            var pavement=FreePoint(stop.transform.position);
            var door=new Vector3(busBounds.max.x+.12f,busBounds.center.y,0);
            player.transform.position=door;foreach(var pair in visibility)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            companion.SetActive(true);companion.transform.position=door+Vector3.down*.3f;
            float t=0;while(t<1)
            {
                t+=Time.unscaledDeltaTime;player.SetCinematicVelocity(Vector2.right*2);
                player.transform.position=Vector3.Lerp(door,pavement,Mathf.Clamp01(t)) + Vector3.up*(Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI)*.12f);
                companion.transform.position=Vector3.Lerp(door,pavement+Vector3.down*.7f,Mathf.Clamp01(t-.15f));
                companionRig.previewAction=ModularStudentRig2D.PreviewAction.Walk;companionRig.previewFacing=StudentFacing.Right;
                yield return null;
            }
            player.transform.position=pavement;player.SetCinematicVelocity(Vector2.zero);
            yield return Drive(busParked,new Vector3(journey.roadTop.x,journey.roadTop.y,busParked.z),2);
            SetBus(false);arrivingBus.position=busParked;
            state.Guidance.arrived=true;state.Save();arrivedNormally=true;CleanupArrival();
        }
        private IEnumerator Drive(Vector3 from,Vector3 to,float duration)
        {float t=0;while(t<duration){t+=Time.unscaledDeltaTime;arrivingBus.position=Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,t/duration));yield return null;}}
        private void CleanupArrival()
        {
            if(!arrivalRunning)return;
            arrivalRunning=false;QuestOneController.CinematicActive=false;
            if(player!=null){player.ActionLocked=false;player.SetCinematicVelocity(Vector2.zero);if(!arrivedNormally&&stop!=null)player.transform.position=stop.transform.position;SyncPlayer();}
            if(playerBody!=null)playerBody.simulated=oldSimulation;
            foreach(var pair in visibility)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            if(arrivingBus!=null){SetBus(false);arrivingBus.position=busParked;}
            if(follow!=null&&previousTarget!=null)follow.SetTarget(previousTarget);
            if(cameraAnchor!=null)Destroy(cameraAnchor);
            PlayerInventoryUI.SuppressForFrame();
        }
        private void Update()
        {
            if(player==null||an==null||arrivalRunning||companion==null||GameFlowUI.IsBlockingGameplay)return;
            if(!state.Guidance.companionParked&&Vector2.Distance(player.transform.position,an.transform.position)<1.7f)
            {state.Guidance.companionParked=true;companion.transform.position=parkedFriend;state.Save();}
            FollowCompanion();
            if(CanTalk&&(Keyboard.current?.eKey.wasPressedThisFrame??false))Talk();
        }
        private void FollowCompanion()
        {
            Vector2 direction=Vector2.zero;
            if(!state.Guidance.companionParked)
            {
                if(trail.Count==0||Vector3.Distance(trail[trail.Count-1],player.transform.position)>.2f)trail.Add(player.transform.position);
                // Follow the route actually walked; don't cut straight through campus walls.
                if(trail.Count>4)
                {
                    Vector3 next=Vector3.MoveTowards(companion.transform.position,trail[0],player.MoveSpeed*Time.deltaTime);direction=next-companion.transform.position;
                    bool blocked=false;
                    foreach(var hit in Physics2D.CircleCastAll(companion.transform.position,.08f,direction.normalized,direction.magnitude))
                        if(!hit.collider.isTrigger&&!hit.transform.IsChildOf(player.transform)){blocked=true;break;}
                    if(!blocked)companion.transform.position=next;
                    if(Vector3.Distance(companion.transform.position,trail[0])<.04f)trail.RemoveAt(0);
                    if(trail.Count>600)trail.RemoveRange(0,trail.Count-600);
                }
            }
            companionRig.previewAction=direction.sqrMagnitude>.000001f?ModularStudentRig2D.PreviewAction.Walk:ModularStudentRig2D.PreviewAction.Idle;
            if(direction.sqrMagnitude>.000001f)companionRig.previewFacing=StudentAnimationFrames.ResolveFacing(direction);
            companion.GetComponent<SpriteRenderer>().sortingOrder=Mathf.RoundToInt(-companion.transform.position.y*100);
        }
        private void Talk()
        {
            var L=new[]{
                new QuestDialogueUI.Line("Player","What's going on out there? Why are trash monsters appearing everywhere?",true),
                new QuestDialogueUI.Line("An","People have been littering and polluting the environment. All that pollution is causing trash monsters to appear.",true),
                new QuestDialogueUI.Line("Player","But why aren't the government and the military taking action?",true),
                new QuestDialogueUI.Line("An","They are working to bring the situation under control, but trash monsters are still appearing in some areas.",true),
                new QuestDialogueUI.Line("Player","So, what should we do now?",true),
                new QuestDialogueUI.Line("An","We can start by not littering. In the spirit of HCMUT students, will you volunteer to help save the environment?"),
                new QuestDialogueUI.Line("Player","I will!"),
                new QuestDialogueUI.Line("An","Great! Let's take the bus to the first location and clean up the area.")};
            QuestDialogueUI.Show(L,()=>{state.Guidance.briefed=true;state.Save();});
        }
        private void OnGUI()
        {
            if(player==null||an==null||GameFlowUI.IsBlockingGameplay||Time.timeScale<=0||HomeBusJourney2D.IsActive)return;
            if((SceneReferences.Find<HomeStation2D>()?.IsOpen??false)||(stop!=null&&stop.IsMenuOpen)||(SceneReferences.Find<MagicalTree2D>()?.IsOpen??false))return;
            var target=specialistQuest!=null&&specialistQuest.Eligible?specialistQuest.NavigationTarget:
                recyclingQuest!=null&&recyclingQuest.Eligible?recyclingQuest.NavigationTarget:!state.Guidance.briefed?an.transform.position:stop.transform.position;
            if(specialistQuest==null||specialistQuest.HasPrimaryMarker)
                QuestNavigation.Draw(CurrentObjective,target,art,QuestEightHome2D.HasTalkPriority?"E — Talk to An":
                    QuestSixHome2D.HasTalkPriority?QuestSixHome2D.InteractionPrompt:
                    QuestFiveHome2D.HasTalkPriority?"E — Talk to Châu":
                    (CanTalk||QuestTwoHome2D.HasTalkPriority||QuestThreeHome2D.HasTalkPriority)?"E — Talk to An":null);
            if(specialistQuest!=null&&specialistQuest.ParallelAvailable)specialistQuest.DrawTreeMarker(art);
        }
        private void OnDestroy(){CleanupArrival();if(companion!=null)Destroy(companion);if(Active==this)Active=null;}
    }
}
