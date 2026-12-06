using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-900)]
    public sealed class QuestSixHome2D : MonoBehaviour
    {
        private static QuestSixHome2D active;
        private QuestOneHome2D home;private PrototypeRunState state;
        private StationGuideNPC2D chau;private AutosorterStation2D platform;
        private HomeStation2D recycling;private CraftingStation2D forge;
        private ChauQuestAnimation2D poses;private GuideRoute2D route;
        private Vector3 homePosition,workPosition;
        private bool speaking,moving,building,blocked,workPointReady;
        private int Step=>state.Guidance.autosorterQuestStep;
        public bool Eligible=>state!=null&&state.AutosorterQuestAvailable;
        public bool Pending=>Eligible&&Step<6;
        private bool Ready=>home!=null&&home.Player!=null&&chau!=null&&platform!=null&&route!=null&&
            poses!=null&&poses.enabled;
        private bool OtherMenu=>PlayerInventoryUI.IsOpen||CraftingStation2D.AnyOpen||
            (recycling!=null&&recycling.IsOpen)||(home!=null&&home.Bus!=null&&home.Bus.IsMenuOpen);
        private bool Paused()=>!Application.isFocused||GameFlowUI.IsBlockingGameplay||OtherMenu||Time.timeScale<=0;
        private bool CanTalk=>Pending&&Ready&&!speaking&&!moving&&!building&&!OtherMenu&&!QuestDialogueUI.IsOpen&&
            !QuestOneController.CinematicActive&&!HomeBusJourney2D.IsActive&&!home.Player.ActionLocked&&
            (Step==0||Step==1||Step==4||blocked)&&Vector2.Distance(home.Player.transform.position,chau.transform.position)<1.7f;
        public static bool HasTalkPriority=>active!=null&&active.CanTalk;
        public static string InteractionPrompt=>active!=null&&active.blocked?"E — Retry Châu's route":
            active!=null&&active.Step==1&&active.HasMaterials?"E — Give materials to Châu":"E — Talk to Châu";
        private bool HasMaterials
        {
            get
            {
                var recipe=CraftingRecipes.Find("autosorting-machine");
                for(int i=0;i<4;i++)if(state.Inventory.Quantity(CraftingRecipes.MaterialIds[i],"material")<recipe.cost[i])return false;
                return true;
            }
        }
        public string CurrentObjective=>Step==0?"Talk to Châu about the autosorter.":Step==1?
            (HasMaterials?"Give the autosorter materials to Châu.":"Gather 2 plastic, 2 foil, 1 battery, 1 gear."):
            Step==2?(blocked?"Clear Châu's path; E near her to retry.":"Châu is heading to the recycling platform."):
            Step==3?"Châu is building the autosorter.":Step==4?"Talk to Châu beside the new machine.":
            Step==5?(blocked?"Clear Châu's path; E near her to retry.":"Châu is returning to the crafting station."):
            "Autosorter ready. Keep recycling!";
        public Vector3 NavigationTarget=>!Ready?transform.position:Step==1&&!HasMaterials&&recycling!=null?
            recycling.transform.position:chau.transform.position;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>active=null;
        private void Awake(){active=this;state=PrototypeRunState.GetOrCreate();}
        public void Initialize(QuestOneHome2D owner)
        {
            home=owner;platform=SceneReferences.Find<AutosorterStation2D>();
            recycling=SceneReferences.Find<HomeStation2D>();forge=SceneReferences.Find<CraftingStation2D>();
            foreach(var guide in FindObjectsByType<StationGuideNPC2D>())if(guide.role==StationGuideNPC2D.GuideRole.Crafting)chau=guide;
            if(chau==null||home.Player==null)return;
            homePosition=chau.transform.position;route=new GuideRoute2D(chau.transform,home.Player.transform);
            poses=chau.GetComponent<ChauQuestAnimation2D>();
            if(poses==null)poses=chau.gameObject.AddComponent<ChauQuestAnimation2D>();
            if(platform!=null)workPointReady=route.FindFree((Vector3)platform.InteractionPoint+Vector3.down*.65f,out workPosition);
            if(!Eligible||!Ready)return;
            // Already-built machines are respected: no repeated payment or replacement.
            if(state.AutosorterBuilt&&Step<4){SetStep(4);}
            if(Step>=3&&Step<=5&&workPointReady){chau.transform.position=workPosition;Physics2D.SyncTransforms();}
        }
        private void Start()
        {
            if(!Pending||!Ready)return;
            if(Step==2||Step==5)BeginWalk();else if(Step==3)BeginConstruction();
        }
        private void SetStep(int value)
        {state.Guidance.autosorterQuestStep=value;state.Save();PlayerInventoryUI.SuppressForFrame();}
        private bool Say(QuestDialogueUI.Line[] script,Action finished)
        {
            if(speaking||QuestDialogueUI.IsOpen)return false;speaking=true;
            chau.SetFacing(StudentAnimationFrames.ResolveFacing(home.Player.transform.position-chau.transform.position));
            if(QuestDialogueUI.Show(script,()=>{speaking=false;chau.SetFacing(StudentFacing.Down);finished?.Invoke();}))return true;
            speaking=false;return false;
        }
        private void Update()
        {
            if(!Pending||!Ready||speaking||moving||building||Paused())return;
            if(!CanTalk||!(Keyboard.current?.eKey.wasPressedThisFrame??false))return;
            PlayerInventoryUI.SuppressForFrame();
            if(blocked){blocked=false;if(Step==3)SetStep(2);BeginWalk();return;}
            if(Step==0)Opening();else if(Step==1)HandIn();else if(Step==4)ExplainMachine();
        }
        private void Opening()
        {
            Say(new[]{
                new QuestDialogueUI.Line("Player","You look like something's bothering you. What's wrong?",true),
                new QuestDialogueUI.Line("Châu","I need to build a trash-sorting machine for my assignment, but I don't have enough materials to finish it.",true),
                new QuestDialogueUI.Line("Player","Don't worry. Let me help you gather what you need!"),
                new QuestDialogueUI.Line("Châu","Thank you! Bring me two recycled plastic, two aluminum foil, one battery and one gear. No recycling points are needed.")},()=>SetStep(1));
        }
        private void HandIn()
        {
            if(!HasMaterials)
            {
                Say(new[]{new QuestDialogueUI.Line("Châu","I still need two recycled plastic, two aluminum foil, one battery and one gear. You can get them by sorting trash at the recycling station.")},null);return;
            }
            if(state.TryAcceptAutosorterQuestMaterials())
            {GameFeedback.Notify("Materials handed to Châu. She's heading to the recycling platform.");BeginWalk();}
        }
        private void BeginWalk()
        {
            if(moving||!Ready)return;
            if(Step==2)
            {
                if(!route.FindFree((Vector3)platform.InteractionPoint+Vector3.down*.65f,out workPosition)){RouteFailed();return;}
                workPointReady=true;
            }
            else if(Step!=5)return;
            moving=true;blocked=false;poses.Building=false;
            bool outward=Step==2;
            StartCoroutine(route.Walk(outward?workPosition:homePosition,Paused,success=>
            {
                moving=false;
                if(!success){RouteFailed();return;}
                chau.SetFacing(StudentFacing.Down);
                if(outward){SetStep(3);BeginConstruction();}else SetStep(6);
            }));
        }
        private void RouteFailed()
        {
            blocked=true;moving=false;building=false;poses.Building=false;
            GameFeedback.Notify("Châu's path is blocked. Clear the way and press E near her to retry.");
        }
        private void BeginConstruction()
        {
            if(building||!Ready)return;
            if(!workPointReady||Vector2.Distance(chau.transform.position,workPosition)>.12f){RouteFailed();return;}
            blocked=false;building=true;StartCoroutine(Construct());
        }
        private IEnumerator Construct()
        {
            poses.BuildFacing=StudentAnimationFrames.ResolveFacing((Vector3)platform.InteractionPoint-chau.transform.position);
            poses.Building=true;float elapsed=0;
            while(elapsed<4.8f)
            {
                if(!Paused())elapsed+=Time.deltaTime;
                yield return null;
            }
            poses.Building=false;building=false;chau.SetFacing(StudentFacing.Down);
            if(state.CompleteAutosorterQuestConstruction())
            {GameFeedback.Play("pickup");GameFeedback.Notify("Autosorter built! Talk to Châu beside the machine.");}
        }
        private void ExplainMachine()
        {
            Say(new[]{
                new QuestDialogueUI.Line("Châu","Thank you so much! Now I can write my report and show the machine to my lecturer."),
                new QuestDialogueUI.Line("Châu","To use it, open the recycling station menu and press Auto Sort. Each press sorts up to five displayed items."),
                new QuestDialogueUI.Line("Châu","If you still have trash left, the next batch appears. Press Auto Sort again to sort those items too. Give it a try and tell me what you think!"),
                new QuestDialogueUI.Line("Player","Wow, that's impressive! I'll try it out and let you know how it goes.")},()=>{SetStep(5);BeginWalk();});
        }
        private void OnDisable(){StopAllCoroutines();moving=building=false;if(poses!=null)poses.Building=false;}
        private void OnDestroy(){if(active==this)active=null;}
    }
}
