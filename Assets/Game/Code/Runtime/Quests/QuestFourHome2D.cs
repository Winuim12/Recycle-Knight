using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-920)]
    public sealed class QuestFourHome2D : MonoBehaviour
    {
        private static QuestFourHome2D active;
        private QuestOneHome2D home;
        private PrototypeRunState state;
        private StationGuideNPC2D binh;
        private MagicalTree2D tree;
        private HomeStation2D recycling;
        private bool speaking;
        private int Step=>state.Guidance.treeQuestStep;
        public bool Eligible=>state!=null&&state.Guidance.Enabled&&state.Guidance.specialistQuestStep>=5;
        public bool Pending=>Eligible&&Step<4;
        private bool Ready=>home!=null&&home.Player!=null&&binh!=null&&tree!=null;
        private bool NearBinh=>Ready&&Vector2.Distance(home.Player.transform.position,binh.transform.position)<1.7f;
        private bool NearTree=>Ready&&Vector2.Distance(home.Player.transform.position,tree.transform.position)<3.5f;
        private bool OtherMenu=>PlayerInventoryUI.IsOpen||CraftingStation2D.AnyOpen||AutosorterStation2D.AnyOpen||
            (recycling!=null&&recycling.IsOpen)||(home!=null&&home.Bus!=null&&home.Bus.IsMenuOpen);
        private bool CanTalk=>Pending&&Ready&&NearBinh&&!speaking&&!OtherMenu&&!QuestDialogueUI.IsOpen&&
            !QuestOneController.CinematicActive&&!HomeBusJourney2D.IsActive&&(Step==0||Step==2||Step==3)&&
            !home.Player.ActionLocked;
        public static bool HasTalkPriority=>active!=null&&active.CanTalk;
        public string CurrentObjective=>Step==0?"Talk to Bình about the magical tree.":
            Step==1?"Clean the tree: stand close and hold E (3s).":
            Step==2?(state.Fertilizer>0?"Right-click near the clean tree to fertilize it.":"Get fertilizer from the green recycling bin."):
            Step==3?"Talk to Bình about your apple.":"Magical tree lesson complete.";
        private Vector3 TreeBase=>tree.transform.position+Vector3.down*.45f;
        private Vector3 Target=>Step==1?TreeBase:Step==2?
            (state.Fertilizer<=0&&recycling!=null?recycling.transform.position:TreeBase):binh.transform.position;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>active=null;
        private void Awake(){active=this;state=PrototypeRunState.GetOrCreate();}
        public void Initialize(QuestOneHome2D owner)
        {
            home=owner;tree=SceneReferences.Find<MagicalTree2D>();recycling=SceneReferences.Find<HomeStation2D>();
            foreach(var guide in FindObjectsByType<StationGuideNPC2D>())
                if(guide.role==StationGuideNPC2D.GuideRole.Tree)binh=guide;
        }
        private void SetStep(int value)
        {state.Guidance.treeQuestStep=value;state.Save();PlayerInventoryUI.SuppressForFrame();}
        private bool Say(QuestDialogueUI.Line[] lines,Action done)
        {
            if(speaking||QuestDialogueUI.IsOpen)return false;
            binh.SetFacing(StudentAnimationFrames.ResolveFacing(home.Player.transform.position-binh.transform.position));
            speaking=true;
            if(QuestDialogueUI.Show(lines,()=>{speaking=false;binh.SetFacing(StudentFacing.Down);done?.Invoke();}))return true;
            speaking=false;return false;
        }
        private void Update()
        {
            if(!Pending||!Ready||speaking||QuestDialogueUI.IsOpen||OtherMenu||GameFlowUI.IsBlockingGameplay||
                Time.timeScale<=0||!Application.isFocused||home.Player.ActionLocked)return;
            if(Step==1&&state.TreeRestored&&NearTree){ExplainFertilizer();return;}
            if(!CanTalk||!(Keyboard.current?.eKey.wasPressedThisFrame??false))return;
            PlayerInventoryUI.SuppressForFrame();
            if(Step==0)Opening();else if(Step==2)ExplainFertilizer();else Closing();
        }
        private void Opening()
        {
            var greeting=new QuestDialogueUI.Line("Bình","Hi! You're our new volunteer, right? I'm having trouble with the magical tree. The pollution has made it sick. Could you help me restore it?",true);
            var answer=new QuestDialogueUI.Line("Player","Of course! What can I do to help?");
            // An earlier restoration is preserved; acknowledge it instead of demanding another clean.
            var instruction=state.TreeRestored?
                new QuestDialogueUI.Line("Bình","You've already cleaned away the pollution—thank you! Let's help the tree grow golden apples."):
                new QuestDialogueUI.Line("Bình","First, we need to clean away the pollution. Stand close to the tree and hold E for three seconds. You only need to clean it once.",true);
            Say(new[]{greeting,answer,instruction},()=>SetStep(1));
        }
        private void ExplainFertilizer()
        {
            Say(new[]{
                new QuestDialogueUI.Line("Bình","Look at those golden leaves! The tree is healthy again. Now we can help it grow golden apples."),
                new QuestDialogueUI.Line("Bình","You'll need fertilizer. You can get it by sorting organic and food waste into the green bin at the recycling station."),
                new QuestDialogueUI.Line("Bình","Once you have some fertilizer in your bag, stand close to the clean tree and right-click. You don't need to open your inventory to use it."),
                new QuestDialogueUI.Line("Bình","Each application uses one fertilizer and adds an apple directly to your Backpack. At first, the tree gives golden apples."),
                new QuestDialogueUI.Line("Bình","After ten applications, it becomes a diamond tree! The blue bar beneath it shows your progress. Your tenth application gives the first diamond apple, and every application after that gives another.")},()=>SetStep(2));
        }
        private void Closing()
        {
            Say(new[]{
                new QuestDialogueUI.Line("Bình","To eat an apple, step away from the tree and anyone you can talk to, then press E to open your inventory. You'll find your apples in your Backpack."),
                new QuestDialogueUI.Line("Bình","Eating a golden apple permanently increases your maximum health by one point. It helps you become tougher for future cleanup runs, but it doesn't refill your current health."),
                new QuestDialogueUI.Line("Bình","Once the tree upgrades, eat its diamond apples the same way. Each one permanently adds five maximum health points, without refilling your current health."),
                new QuestDialogueUI.Line("Player","So the waste we recycle can help the tree—and help us get stronger too!"),
                new QuestDialogueUI.Line("Bình","Exactly! Thank you so much for helping me restore the tree. Keep fertilizing it to unlock diamond apples!"),
                new QuestDialogueUI.Line("Player","You're welcome, Bình! I'm glad I could help.")},()=>SetStep(4));
        }
        public void DrawMarker(QuestOneArt art)
        {
            if(!Pending||!Ready||OtherMenu)return;
            QuestNavigation.Draw(CurrentObjective,Target,art,CanTalk?"E — Talk to Bình":null);
        }
        private void OnDestroy(){if(active==this)active=null;}
    }
}
