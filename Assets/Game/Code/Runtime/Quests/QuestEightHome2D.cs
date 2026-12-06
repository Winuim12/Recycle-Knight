using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-880)]
    public sealed class QuestEightHome2D : MonoBehaviour
    {
        private static QuestEightHome2D active;
        private QuestOneHome2D home;private PrototypeRunState state;
        private HomeStation2D recycling;private bool speaking;
        public bool Eligible=>state!=null&&state.Guidance.Enabled&&state.Map2Completed;
        public bool Pending=>Eligible&&!state.BossDefeated;
        private bool Ready=>home!=null&&home.An!=null&&home.Player!=null&&home.Bus!=null;
        private bool OtherMenu=>PlayerInventoryUI.IsOpen||CraftingStation2D.AnyOpen||
            (recycling!=null&&recycling.IsOpen)||(home!=null&&home.Bus!=null&&home.Bus.IsMenuOpen);
        private bool CanTalk=>Pending&&Ready&&!state.Guidance.bossBriefed&&!speaking&&!QuestDialogueUI.IsOpen&&
            !OtherMenu&&!QuestOneController.CinematicActive&&!HomeBusJourney2D.IsActive&&!home.Player.ActionLocked&&
            state.Guidance.specialistQuestStep>=6&&Vector2.Distance(home.Player.transform.position,home.An.transform.position)<1.7f;
        public static bool HasTalkPriority=>active!=null&&active.CanTalk;
        public string CurrentObjective=>state.BossDefeated?"Quest 8 complete: the final boss is defeated!":
            !state.Guidance.bossBriefed?"Quest 8: Talk to An about the final boss.":"Quest 8: Prepare, then take the bus to the boss.";
        public Vector3 NavigationTarget=>!Ready?transform.position:state.Guidance.bossBriefed?home.Bus.transform.position:home.An.transform.position;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>active=null;
        private void Awake(){active=this;state=PrototypeRunState.GetOrCreate();}
        public void Initialize(QuestOneHome2D owner){home=owner;recycling=SceneReferences.Find<HomeStation2D>();}
        private void Update()
        {
            if(!CanTalk||!Application.isFocused||GameFlowUI.IsBlockingGameplay||Time.timeScale<=0||
                !(Keyboard.current?.eKey.wasPressedThisFrame??false))return;
            PlayerInventoryUI.SuppressForFrame();speaking=true;
            home.An.SetFacing(StudentAnimationFrames.ResolveFacing(home.Player.transform.position-home.An.transform.position));
            if(!QuestDialogueUI.Show(new[]{
                new QuestDialogueUI.Line("An","Wow, impressive! You've cleaned up almost all the polluted areas."),
                new QuestDialogueUI.Line("An","But there's still one threat left—a powerful trash monster. Make sure you're well prepared before you face it.",true),
                new QuestDialogueUI.Line("Player","Don't worry. I'll get ready and face it to protect our environment!"),
                new QuestDialogueUI.Line("An","Thank you so much! Break a leg out there!")},()=>
                {
                    speaking=false;state.Guidance.bossBriefed=true;state.Guidance.bossUnlocked=true;state.Save();
                    home.An.SetFacing(StudentFacing.Down);PlayerInventoryUI.SuppressForFrame();
                    GameFeedback.Notify("Boss destination unlocked. Prepare your equipment, then take the bus.");
                }))speaking=false;
        }
        private void OnDisable(){speaking=false;}
        private void OnDestroy(){if(active==this)active=null;}
    }
}
