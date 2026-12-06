using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-930)]
    public sealed class QuestThreeHome2D : MonoBehaviour
    {
        private static QuestThreeHome2D active;
        private QuestOneHome2D home;private QuestTwoHome2D escort;
        private PrototypeRunState state;private StationGuideNPC2D binh,chau;
        private HomeStation2D recycling;
        private bool walking,dialogueRunning,missingNotice;
        private int Step=>state.Guidance.specialistQuestStep;
        public bool Eligible=>state!=null&&state.Guidance.Enabled&&state.Guidance.recyclingQuestStep>=6&&state.Guidance.map1Runs>=2;
        private bool Ready=>home!=null&&home.An!=null&&home.Player!=null&&escort!=null&&binh!=null&&chau!=null;
        private bool NearAn=>Ready&&Vector2.Distance(home.Player.transform.position,home.An.transform.position)<1.7f;
        private bool OtherMenu=>PlayerInventoryUI.IsOpen||CraftingStation2D.AnyOpen||AutosorterStation2D.AnyOpen||
            (recycling!=null&&recycling.IsOpen)||(home!=null&&home.Bus!=null&&home.Bus.IsMenuOpen)||
            (SceneReferences.Find<MagicalTree2D>()?.IsOpen??false);
        public bool CanTalk=>Eligible&&Ready&&!walking&&!dialogueRunning&&NearAn&&!OtherMenu&&(Step==0||Step==1||Step==3||Step==5);
        public static bool HasTalkPriority=>active!=null&&active.CanTalk;
        public bool ParallelAvailable=>Eligible&&Step>=5;
        private QuestFourHome2D TreeLesson=>GetComponent<QuestFourHome2D>();
        private QuestFiveHome2D CraftingLesson=>GetComponent<QuestFiveHome2D>();
        private QuestSixHome2D AutosorterLesson=>GetComponent<QuestSixHome2D>();
        private QuestSevenHome2D MapTwoQuest=>GetComponent<QuestSevenHome2D>();
        private QuestEightHome2D BossQuest=>GetComponent<QuestEightHome2D>();
        private bool NeedsMapOneVictory=>ParallelAvailable&&state.Guidance.craftingQuestStep>=4&&!state.Map1Completed;
        public bool HasPrimaryMarker=>!ParallelAvailable||CraftingLesson==null||CraftingLesson.Pending||NeedsMapOneVictory||
            AutosorterLesson!=null&&AutosorterLesson.Pending||MapTwoQuest!=null&&MapTwoQuest.Pending||BossQuest!=null&&BossQuest.Pending;
        public static bool ParallelQuestsAvailable=>active!=null&&active.ParallelAvailable;
        public string CurrentObjective=>Step==0?"Talk to An about upgrading your gear.":
            Step==1?"Follow An to meet Bình at the magical tree.":Step==2?"Meet An and Bình at the magical tree.":
            Step==3?"Follow An to meet Châu at the crafting station.":Step==4?"Meet An and Châu at the crafting station.":
            ParallelObjective;
        private string ParallelObjective
        {
            get
            {
                string tree=TreeLesson!=null&&TreeLesson.Pending?TreeLesson.CurrentObjective:"";
                string craft=CraftingLesson!=null&&CraftingLesson.Pending?CraftingLesson.CurrentObjective:"";
                if(state.Guidance.craftingQuestStep>=4)
                    craft=NeedsMapOneVictory?"Clear Map 1 successfully for Quest 6.":
                        MapTwoQuest!=null&&MapTwoQuest.Eligible?MapTwoQuest.CurrentObjective:
                        AutosorterLesson!=null?AutosorterLesson.CurrentObjective:"Talk to Châu about the autosorter.";
                if(BossQuest!=null&&BossQuest.Eligible)
                {
                    // Keep unfinished specialists visible if Map2 was won before their return.
                    if((CraftingLesson==null||!CraftingLesson.Pending)&&(AutosorterLesson==null||!AutosorterLesson.Pending))craft="";
                    craft+=(craft.Length>0?"\n":"")+BossQuest.CurrentObjective;
                }
                return tree.Length>0?tree+(craft.Length>0?"\n"+craft:""):craft.Length>0?craft:"Specialist lessons complete.";
            }
        }
        public Vector3 NavigationTarget=>BossQuest!=null&&BossQuest.Pending?BossQuest.NavigationTarget:
            NeedsMapOneVictory&&home.Bus!=null?home.Bus.transform.position:
            MapTwoQuest!=null&&MapTwoQuest.Pending?MapTwoQuest.NavigationTarget:
            AutosorterLesson!=null&&AutosorterLesson.Pending?AutosorterLesson.NavigationTarget:
            ParallelAvailable&&CraftingLesson!=null&&CraftingLesson.Pending?CraftingLesson.NavigationTarget:
            ParallelAvailable&&chau!=null?chau.transform.position:home.An.transform.position;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>active=null;
        private void Awake(){active=this;state=PrototypeRunState.GetOrCreate();}
        public void Initialize(QuestOneHome2D owner,QuestTwoHome2D routeOwner)
        {
            home=owner;escort=routeOwner;recycling=SceneReferences.Find<HomeStation2D>();
            foreach(var guide in FindObjectsByType<StationGuideNPC2D>())
            {
                if(guide.role==StationGuideNPC2D.GuideRole.Tree)binh=guide;
                if(guide.role==StationGuideNPC2D.GuideRole.Crafting)chau=guide;
            }
            if(!Eligible||!Ready)return;
            // Resume from the previous conversation checkpoint; never move the player or parked friend.
            if(Step==2||Step==3)home.An.transform.position=MeetingPoint(binh);
            else if(Step==4||Step==5)home.An.transform.position=MeetingPoint(chau);
            else home.An.transform.position=home.FreePoint(home.RecyclingPosition);
            Physics2D.SyncTransforms();
            if(Step>=5)UnlockParallel();
        }
        private Vector3 MeetingPoint(StationGuideNPC2D guide)=>home.FreePoint(guide.transform.position+new Vector3(-.65f,-.65f,0));
        private void Start(){if(Eligible&&Ready&&(Step==1||Step==3||Step==5))BeginCurrentWalk();}
        private void UnlockParallel()
        {
            var g=state.Guidance;
            if(g.treeUnlocked&&g.craftingUnlocked)return;
            g.treeUnlocked=g.craftingUnlocked=true;state.Save();
        }
        private void SetStep(int value)
        {
            state.Guidance.specialistQuestStep=value;
            if(value>=5)state.Guidance.treeUnlocked=state.Guidance.craftingUnlocked=true;
            state.Save();PlayerInventoryUI.SuppressForFrame();
        }
        private void Update()
        {
            if(!Eligible)return;
            if(!Ready){if(!missingNotice){missingNotice=true;GameFeedback.Notify("The specialist guides are unavailable in this scene.");}return;}
            if(walking||dialogueRunning||GameFlowUI.IsBlockingGameplay||OtherMenu||!Application.isFocused)return;
            if(Step==2&&NearAn&&Vector2.Distance(home.Player.transform.position,binh.transform.position)<2.8f){IntroduceBinh();return;}
            if(Step==4&&NearAn&&Vector2.Distance(home.Player.transform.position,chau.transform.position)<2.8f){IntroduceChau();return;}
            if(CanTalk&&(Keyboard.current?.eKey.wasPressedThisFrame??false))
            {PlayerInventoryUI.SuppressForFrame();if(Step==0)ReturnConversation();else BeginCurrentWalk();}
        }
        private bool Say(QuestDialogueUI.Line[] script,Action finished)
        {
            if(dialogueRunning||QuestDialogueUI.IsOpen)return false;
            dialogueRunning=true;
            if(QuestDialogueUI.Show(script,()=>{dialogueRunning=false;finished?.Invoke();}))return true;
            dialogueRunning=false;return false;
        }
        private void ReturnConversation()
        {
            Say(new[]{
                new QuestDialogueUI.Line("Player","The monsters are still too hard to defeat.",true),
                new QuestDialogueUI.Line("An","Sorry! I forgot to explain how to upgrade your weapons. Let me introduce you to someone who can help. Follow me!",true)},
                ()=>{SetStep(1);BeginCurrentWalk();});
        }
        private void FaceGroup(StationGuideNPC2D specialist)
        {
            home.An.SetFacing(StudentAnimationFrames.ResolveFacing(specialist.transform.position-home.An.transform.position));
            specialist.SetFacing(StudentAnimationFrames.ResolveFacing(home.Player.transform.position-specialist.transform.position));
        }
        private void IntroduceBinh()
        {
            FaceGroup(binh);
            Say(new[]{
                new QuestDialogueUI.Line("An","Hi, Bình! This is our new volunteer. They're helping us clean up the polluted areas."),
                new QuestDialogueUI.Line("Bình","Great! Nice to meet you. I look after our school's magical tree. It's been affected by the pollution too. When you have time, come back and help me clean it up."),
                new QuestDialogueUI.Line("An","You can visit Bình later to lend a hand. He has some great advice about restoring the environment—trust me!"),
                new QuestDialogueUI.Line("An","Now, let's meet someone who can help you upgrade your gear.")},
                ()=>{binh.SetFacing(StudentFacing.Down);SetStep(3);BeginCurrentWalk();});
        }
        private void IntroduceChau()
        {
            FaceGroup(chau);
            Say(new[]{
                new QuestDialogueUI.Line("An","Hi, Châu! Meet our new volunteer. They're helping us clean up the polluted areas."),
                new QuestDialogueUI.Line("Châu","Hey! Nice to meet you. I'm up to my goggles in engineering projects. Come back when you have time—I could use a hand building things!"),
                new QuestDialogueUI.Line("An","Wait… did you take the Faculty of Mechanical Engineering's machine and bring it here?",true),
                new QuestDialogueUI.Line("Châu","Haha! Anything for science!"),
                new QuestDialogueUI.Line("An","Come back later and give Châu a hand. She knows a lot about engineering—and turning recycled materials into useful gear. Trust me!"),
                new QuestDialogueUI.Line("An","If you need anything else, you can find me at the recycling station. See you around!")},
                ()=>{chau.SetFacing(StudentFacing.Down);SetStep(5);BeginCurrentWalk();});
        }
        private void BeginCurrentWalk()
        {
            if(walking||!Ready)return;
            Vector3 target;int next;bool wait;
            if(Step==1){target=MeetingPoint(binh);next=2;wait=true;}
            else if(Step==3){target=MeetingPoint(chau);next=4;wait=true;}
            else if(Step==5){target=home.RecyclingPosition;next=6;wait=false;}
            else return;
            walking=true;
            StartCoroutine(escort.WalkGuideTo(target,wait,success=>{walking=false;if(success)SetStep(next);}));
        }
        public void DrawTreeMarker(QuestOneArt art)
        {
            if(!ParallelAvailable)return;
            if(TreeLesson!=null){TreeLesson.DrawMarker(art);return;}
            if(binh!=null)QuestNavigation.Draw(CurrentObjective,binh.transform.position,art);
        }
        private void OnDisable(){StopAllCoroutines();walking=false;}
        private void OnDestroy(){if(active==this)active=null;}
    }
}
