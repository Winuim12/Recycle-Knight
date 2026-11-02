using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    // Quest2 owns An's escort and lesson; the shared home controller retains arrival/companion ownership.
    [DefaultExecutionOrder(-935)]
    public sealed class QuestTwoHome2D : MonoBehaviour
    {
        private static QuestTwoHome2D active;
        private QuestOneHome2D home;private PrototypeRunState state;private HomeStation2D station;
        private bool dialogueRunning,teachingBins,escortRunning,inventorySeen,practiceReady;

        private int Step=>state.Guidance.recyclingQuestStep;
        public bool Eligible=>state!=null&&state.Guidance.Enabled&&state.Guidance.briefed&&state.Guidance.map1Runs>=1;
        private bool NearAn=>home!=null&&home.Player!=null&&home.An!=null&&Vector2.Distance(home.Player.transform.position,home.An.transform.position)<1.7f;
        private bool NearStation=>station!=null&&home!=null&&home.Player!=null&&Vector2.Distance(home.Player.transform.position,station.transform.position)<1.95f;
        public bool CanTalk=>Eligible&&!dialogueRunning&&!escortRunning&&NearAn&&
            (Step==0||Step==1||Step==4||Step==5)&&!(station!=null&&station.IsOpen)&&!OtherMenu;
        public static bool HasTalkPriority=>active!=null&&active.CanTalk;
        public static bool DrawMenuBehindDialogue=>active!=null&&active.teachingBins&&QuestDialogueUI.IsOpen;
        public static bool SortingActive=>active!=null&&active.Eligible&&active.Step==4&&active.practiceReady;
        public static bool HighlightBag=>SortingActive||(DrawMenuBehindDialogue&&(QuestDialogueUI.CurrentLine==1||QuestDialogueUI.CurrentLine==2));
        public static int HighlightBin=>DrawMenuBehindDialogue&&QuestDialogueUI.CurrentLine>=3&&QuestDialogueUI.CurrentLine<=6?QuestDialogueUI.CurrentLine-3:-1;
        private bool OtherMenu=>PlayerInventoryUI.IsOpen||CraftingStation2D.AnyOpen||AutosorterStation2D.AnyOpen||
            (home!=null&&home.Bus!=null&&home.Bus.IsMenuOpen)||(SceneReferences.Find<MagicalTree2D>()?.IsOpen??false);
        public string CurrentObjective=>Step==0?"Talk to An about your first run.":Step==1?"Follow An to the recycling station.":
            Step==2?"Meet An at the recycling station.":Step==3?"Close the station menu, step away, then press E to check your Backpack.":
            Step==4?practiceReady?"Drag a piece of trash into its matching bin.":"Return to An at the recycling station.":
            Step==5?"Talk to An to finish the recycling lesson.":"Take the bus to Map 1 for another cleanup run.";
        public Vector3 NavigationTarget=>Step==6&&home.Bus!=null?home.Bus.transform.position:
            Step==3&&home.Player!=null?home.Player.transform.position:home.An.transform.position;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>active=null;
        private void Awake(){active=this;state=PrototypeRunState.GetOrCreate();}
        public void Initialize(QuestOneHome2D owner)
        {
            home=owner;station=SceneReferences.Find<HomeStation2D>();
        }
        private void Start(){if(Eligible&&Step==1)BeginEscort();}
        private void SetStep(int value){state.Guidance.recyclingQuestStep=value;state.Save();PlayerInventoryUI.SuppressForFrame();}
        private void Update()
        {
            if(!Eligible||home==null||home.Player==null||home.An==null||station==null)return;
            // Inventory pauses gameplay; observe it before checking application/menu blocking.
            if(Step==3)
            {
                if(PlayerInventoryUI.IsOpen)inventorySeen=true;
                else if(inventorySeen&&!QuestDialogueUI.IsOpen){inventorySeen=false;SetStep(4);}
            }
            if(dialogueRunning||escortRunning||GameFlowUI.IsBlockingGameplay||OtherMenu||!Application.isFocused)return;
            if(Step==2&&NearAn&&NearStation){ExplainBins();return;}
            if(Step==4&&practiceReady&&(state.SortedCount>state.Guidance.recyclingSortedBaseline||state.UnsortedCount==0))
            {SetStep(5);station.CloseForGuide();FinishLesson();return;}
            if(CanTalk&&(Keyboard.current?.eKey.wasPressedThisFrame??false))
            {
                PlayerInventoryUI.SuppressForFrame();
                if(Step==0)FirstReturn();else if(Step==1)BeginEscort();else if(Step==4)BeginPractice();else if(Step==5)FinishLesson();
            }
        }
        private bool Say(QuestDialogueUI.Line[] lines,Action finished)
        {
            if(dialogueRunning||QuestDialogueUI.IsOpen)return false;
            dialogueRunning=true;
            if(QuestDialogueUI.Show(lines,()=>{dialogueRunning=false;teachingBins=false;finished?.Invoke();}))return true;
            dialogueRunning=false;teachingBins=false;return false;
        }
        private void FirstReturn()
        {
            state.Guidance.recyclingSortedBaseline=state.SortedCount;state.Save();
            Say(new[]{
                new QuestDialogueUI.Line("An","Facing trash monsters for the first time is tough, isn't it? That's why we shouldn't litter—it only creates more of them."),
                new QuestDialogueUI.Line("Player","The monsters are really strong. How can I defeat them?",true),
                new QuestDialogueUI.Line("An","I'll help you get stronger. Follow me!")},
                ()=>{SetStep(1);BeginEscort();});
        }
        private void ExplainBins()
        {
            if(!station.OpenForGuide())return;
            teachingBins=true;
            Say(new[]{
                new QuestDialogueUI.Line("An","This is the recycling station. Let's sort the trash you collected."),
                new QuestDialogueUI.Line("An","Drag each piece of trash out of your bag and drop it into the matching open bin."),
                new QuestDialogueUI.Line("An","Your bag shows up to five pieces at a time. When you sort one, another appears if you still have trash left."),
                new QuestDialogueUI.Line("An","The grey bin is for other waste. Each piece you put in it earns recycling points. You'll use those points to learn recipes later."),
                new QuestDialogueUI.Line("An","The blue bin is for recyclable waste. When its bar fills up, you'll receive either aluminum foil or recycled plastic."),
                new QuestDialogueUI.Line("An","The green bin is for organic and food waste. Fill its bar to receive fertilizer."),
                new QuestDialogueUI.Line("An","The yellow bin is for hazardous waste. When its bar fills up, you'll receive either a battery or a gear."),
                new QuestDialogueUI.Line("An","Keep the materials you earn. Later, you'll use them to craft weapons, armor and useful equipment. To check them, close the recycling menu, step away from the station, and press E to open your inventory. Look in your Backpack to see your materials. You can only open your inventory here at school.")},
                ()=>SetStep(3));
        }
        private void BeginPractice()
        {
            if(!NearStation){GameFeedback.Notify("Move a little closer to the recycling station, then talk to An.");return;}
            if(state.SortedCount>state.Guidance.recyclingSortedBaseline){SetStep(5);FinishLesson();return;}
            if(state.UnsortedCount==0)
            {
                Say(new[]{new QuestDialogueUI.Line("An","Your bag is empty for now. Bring some trash back after your next run and try sorting it here.")},()=>{SetStep(5);FinishLesson();});
                return;
            }
            if(!station.OpenForGuide())return;
            practiceReady=true;teachingBins=true;
            Say(new[]{new QuestDialogueUI.Line("An","Give it a try—sort a piece of trash into the correct bin.")},()=>practiceReady=true);
        }
        private void FinishLesson()
        {
            if(station.IsOpen)station.CloseForGuide();
            Say(new[]{new QuestDialogueUI.Line("An","Got it? Great! Let's take the bus again and try cleaning up more of the area. Let's go!")},()=>{practiceReady=false;SetStep(6);});
        }
        private void BeginEscort(){if(!escortRunning){escortRunning=true;StartCoroutine(Escort());}}
        private IEnumerator Escort()
        {
            yield return WalkGuideTo(home.RecyclingPosition,true,success=>{if(success)SetStep(2);escortRunning=false;});
        }
        // Shared full-footprint pathing for Quest 2, introductions and An's solo return.
        internal IEnumerator WalkGuideTo(Vector3 destination,bool waitForPlayer,Action<bool> completed)
        {
            var route=new GuideRoute2D(home.An.transform,home.Player.transform);
            yield return route.Walk(destination,
                ()=>GameFlowUI.IsBlockingGameplay||OtherMenu||(station!=null&&station.IsOpen)||
                    waitForPlayer&&Vector2.Distance(home.Player.transform.position,home.An.transform.position)>=3.2f,
                success=>
                {
                    home.An.SetFacing(StudentFacing.Down);
                    if(!success)GameFeedback.Notify("An's path is blocked. Clear the way, then press E near her to retry.");
                    completed?.Invoke(success);
                });
        }
        private void OnDisable(){StopAllCoroutines();escortRunning=false;teachingBins=false;}
        private void OnDestroy(){if(active==this)active=null;}
    }
}

