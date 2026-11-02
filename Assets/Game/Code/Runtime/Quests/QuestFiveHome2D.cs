using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-910)]
    public sealed class QuestFiveHome2D : MonoBehaviour
    {
        private static QuestFiveHome2D active;
        private QuestOneHome2D home;
        private PrototypeRunState state;
        private StationGuideNPC2D chau;
        private CraftingStation2D station;
        private HomeStation2D recycling;
        private bool speaking,teaching;
        private int Step=>state.Guidance.craftingQuestStep;
        public bool Eligible=>state!=null&&state.Guidance.Enabled&&state.Guidance.specialistQuestStep>=5;
        public bool Pending=>Eligible&&Step<4;
        private bool Ready=>home!=null&&home.Player!=null&&chau!=null&&station!=null;
        private bool OtherMenu=>PlayerInventoryUI.IsOpen||CraftingStation2D.AnyOpen||AutosorterStation2D.AnyOpen||
            (recycling!=null&&recycling.IsOpen)||(home!=null&&home.Bus!=null&&home.Bus.IsMenuOpen);
        private bool CanTalk=>Pending&&Ready&&!speaking&&!OtherMenu&&!QuestDialogueUI.IsOpen&&
            !QuestOneController.CinematicActive&&!HomeBusJourney2D.IsActive&&!home.Player.ActionLocked&&
            (Step==0||Step==3)&&Vector2.Distance(home.Player.transform.position,chau.transform.position)<1.7f;
        public static bool HasTalkPriority=>active!=null&&active.CanTalk;
        public static bool IsTeachingWorkbench=>active!=null&&active.teaching&&QuestDialogueUI.IsOpen&&
            active.station!=null&&active.station.IsOpen;
        private bool NeedsMaterials
        {
            get
            {
                foreach(var recipe in CraftingRecipes.Forge)
                {
                    if(!state.KnowsRecipe(recipe.id))continue;
                    bool enough=true;
                    for(int i=0;i<4;i++)if(state.Inventory.Quantity(CraftingRecipes.MaterialIds[i],"material")<recipe.cost[i]){enough=false;break;}
                    if(enough)return false;
                }
                return true;
            }
        }
        public string CurrentObjective=>Step==0?"Talk to Châu about crafting.":Step==1?"Open Châu's workbench with E.":
            Step==2?(NeedsMaterials?"Recycle trash for crafting materials.":"Forge equipment at Châu's workbench."):
            Step==3?"Return to Châu with your equipment.":"Crafting lesson complete.";
        public Vector3 NavigationTarget=>!Ready?transform.position:Step==0||Step==3?chau.transform.position:
            Step==2&&NeedsMaterials&&recycling!=null?recycling.transform.position:(Vector3)station.InteractionPoint;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>active=null;
        private void Awake(){active=this;state=PrototypeRunState.GetOrCreate();}
        public void Initialize(QuestOneHome2D owner)
        {
            home=owner;station=SceneReferences.Find<CraftingStation2D>();recycling=SceneReferences.Find<HomeStation2D>();
            foreach(var npc in FindObjectsByType<StationGuideNPC2D>())
                if(npc.role==StationGuideNPC2D.GuideRole.Crafting)chau=npc;
        }
        private void SetStep(int value)
        {state.Guidance.craftingQuestStep=value;state.Save();PlayerInventoryUI.SuppressForFrame();}
        private bool Say(QuestDialogueUI.Line[] lines,Action done)
        {
            if(speaking||QuestDialogueUI.IsOpen)return false;
            chau.SetFacing(StudentAnimationFrames.ResolveFacing(home.Player.transform.position-chau.transform.position));
            speaking=true;
            if(QuestDialogueUI.Show(lines,()=>{speaking=false;chau.SetFacing(StudentFacing.Down);done?.Invoke();}))return true;
            speaking=false;return false;
        }
        private void Update()
        {
            if(!Pending||!Ready||speaking||QuestDialogueUI.IsOpen||!Application.isFocused)return;
            // The workbench pauses world time, so this checkpoint intentionally precedes
            // the usual paused-world/menu guards. The lesson keeps the table read-only.
            if(Step==1&&station.IsOpen&&!GameFlowUI.IsApplicationMenuOpen){ExplainWorkbench();return;}
            if(OtherMenu||GameFlowUI.IsBlockingGameplay||Time.timeScale<=0||home.Player.ActionLocked)return;
            if(!CanTalk||!(Keyboard.current?.eKey.wasPressedThisFrame??false))return;
            PlayerInventoryUI.SuppressForFrame();
            if(Step==0)Opening();else Closing();
        }
        private void Opening()
        {
            Say(new[]{
                new QuestDialogueUI.Line("Châu","Hi there! You're our new volunteer, right? I've got a mountain of crafting projects to finish. Could you give me a hand?",true),
                new QuestDialogueUI.Line("Player","Sure! How can I help?"),
                new QuestDialogueUI.Line("Châu","Let's turn some recycled materials into equipment! Walk up to the crafting station and press E to open the workbench.")},()=>SetStep(1));
        }
        private void ExplainWorkbench()
        {
            teaching=true;
            if(!Say(new[]{
                new QuestDialogueUI.Line("Châu","Start by selecting a recipe on the left. The plastic tube recipe is already yours—you don't need to spend any recycling points to learn it."),
                new QuestDialogueUI.Line("Châu","For other equipment, use recycling points to learn its recipe. Once you've learned a recipe, you keep it. You'll still need its materials each time you craft an item."),
                new QuestDialogueUI.Line("Châu","Below the recipe list, you'll see the item's picture, the materials it needs, and its damage or armor points. Each number comes before its material icon."),
                new QuestDialogueUI.Line("Châu","A plastic tube needs one recycled plastic and one aluminum foil. If you're short on materials, sort more trash at the recycling station and come back."),
                new QuestDialogueUI.Line("Châu","Drag the materials from the bag below onto the table, one piece at a time. Another piece of the same material will appear if you still have some left. Add the amounts shown in the recipe."),
                new QuestDialogueUI.Line("Châu","When all the materials are on the table, move your mouse over it. Your cursor becomes a hammer! Click repeatedly to raise the forging bar."),
                new QuestDialogueUI.Line("Châu","Keep hammering—the bar drops between hits. Push it all the way up to green to finish your equipment."),
                new QuestDialogueUI.Line("Châu","Don't worry if the bar falls. You won't lose materials just for slowing down. They are only used when you finish crafting the item.")},()=>{teaching=false;SetStep(2);}))teaching=false;
        }
        private void Closing()
        {
            Say(new[]{
                new QuestDialogueUI.Line("Châu","Nice work! Your new equipment is in your Backpack. Close the workbench, step away from stations and anyone you can talk to, then press E to open your inventory."),
                new QuestDialogueUI.Line("Châu","Click your weapon, then click the weapon slot to equip it. Armor goes into the armor slot the same way."),
                new QuestDialogueUI.Line("Châu","Weapons help you defeat monsters. The plastic tube deals two damage per hit. You can craft stronger weapons later, and the air gun lets you attack from a distance."),
                new QuestDialogueUI.Line("Châu","Armor protects you from attacks. Each armor point blocks one enemy attack, whatever its damage, and gives you one second of protection to get away."),
                new QuestDialogueUI.Line("Châu","Used armor points won't return during a run. They refill when the run ends, even if you're defeated. Better armor gives you more points, and energy armor also reflects the damage of a blocked attack."),
                new QuestDialogueUI.Line("Player","So sorting trash gives us the materials to make better equipment. That should make the next cleanup easier!"),
                new QuestDialogueUI.Line("Châu","Exactly! Thanks for helping me craft some equipment. Come back whenever you're ready to make something new!"),
                new QuestDialogueUI.Line("Player","You're welcome, Châu! Thanks for showing me how it works.")},()=>SetStep(4));
        }
        private void OnDisable()
        {
            if(teaching){teaching=false;QuestDialogueUI.Cancel();if(station!=null)station.CloseForGuide();}
            speaking=false;
        }
        private void OnDestroy(){if(active==this)active=null;}
    }
}
