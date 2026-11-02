using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class MapOneTutorial2D : MonoBehaviour
    {
        private static MapOneTutorial2D active;
        public static bool IsRunning=>active!=null;
        public static bool AllowAttacks=>active==null||active.step>=4;
        public static bool AllowPickups=>active==null||active.step>=3;
        private ProceduralCleanupMap2D map;private PlayerMovement2D player;
        private PlayerHealth2D health;private CleanupProgress2D progress;private QuestOneArt art;
        private readonly List<GameObject> suspended=new List<GameObject>();
        private WasteItem2D firstTrash;private TargetHealth2D practice;
        private int step;private string objective;
        private Vector3 target;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>active=null;
        private void Awake(){active=this;art=QuestOneArt.Load();}
        private IEnumerator Start()
        {
            map=SceneReferences.Find<ProceduralCleanupMap2D>();
            if(map==null||map.destinationId!="PrototypeMap"){enabled=false;yield break;}
            player=map.player.GetComponent<PlayerMovement2D>();health=map.player.GetComponent<PlayerHealth2D>();progress=map.Progress;
            foreach(var enemy in FindObjectsByType<TargetHealth2D>())Suspend(enemy.gameObject);
            foreach(var item in FindObjectsByType<WasteItem2D>())Suspend(item.gameObject);
            step=1;objective="Tutorial: move with WASD";target=player.transform.position;
            yield return Speak("Let's start with movement. Use W, A, S and D to move around.",false,0);
            var start=player.transform.position;
            while(Vector2.Distance(start,player.transform.position)<.8f)yield return null;
            step=3;target=FindOpenNear(player.transform.position,1);
            firstTrash=map.CreateWaste("tutorial-first-pickup",WasteCategory.Recyclable,target);
            objective="Tutorial: right-click the highlighted trash";
            yield return Speak("See that piece of trash? Move close to it, then right-click it to pick it up with your grabber and put it in your trash bag.",false,1);
            int before=progress.Bag.Count;
            while(progress.Bag.Count==before||(player.GetComponent<PlayerCollect2D>()?.IsCollecting??false))yield return null;
            var state=PrototypeRunState.GetOrCreate();
            yield return Speak("HP is your health. Enemy attacks reduce it. You currently have "+health.CurrentHealth+" / "+health.MaximumHealth+" HP. Your attack damage is "+(state.EquippedWeaponDamage>0?state.EquippedWeaponDamage:state.BaseAttackDamage+state.AttackDamageBonus)+". Damage tells you how much health each hit removes from an enemy.",true,4);
            step=4;target=FindOpenNear(player.transform.position,2.8f);practice=map.CreateTutorialEnemy(target);
            objective="Tutorial: defeat the 1 HP practice monster";
            yield return Speak("A trash monster is approaching! Left-click or press Space to attack. This practice monster has only 1 HP. Keep your distance when it warns you before biting.",true,2);
            while(practice!=null&&practice.CurrentHealth>0)yield return null;
            step=5;objective="Tutorial: finish the cleanup";
            yield return Speak("Defeat every monster and collect all the trash, including the items monsters drop. Watch the remaining enemies and trash on your HUD. When both reach zero, press E to return to school. Your collected trash is kept even if you are defeated.",false,7);
            state.Guidance.tutorialDone=true;state.Save();Restore();Destroy(this);
        }
        private void Suspend(GameObject host){if(host.activeSelf){suspended.Add(host);host.SetActive(false);}}
        private Vector3 FindOpenNear(Vector3 origin,float distance)
        {
            // Use the seeded walk grid and physical footprints; never place lesson items inside walls.
            for(int ring=0;ring<8;ring++)for(int i=0;i<16;i++)
            {
                var p=origin+new Vector3(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*(distance+ring*.25f);
                int x=Mathf.FloorToInt(p.x)+18,y=Mathf.FloorToInt(p.y)+14;
                if(x<1||x>=35||y<1||y>=27||!map.Layout.Walk[x,y])continue;
                bool blocked=false;foreach(var c in Physics2D.OverlapCircleAll(p,.35f))if(!c.isTrigger&&!c.transform.IsChildOf(player.transform)){blocked=true;break;}
                if(!blocked)return p;
            }
            return origin;
        }
        private IEnumerator Speak(string text,bool frown,int icon)
        {
            while(QuestDialogueUI.IsOpen)yield return null;
            bool done=false;
            if(!QuestDialogueUI.Show(new[]{new QuestDialogueUI.Line("An",text,frown,icon)},()=>done=true))yield break;
            while(!done)yield return null;
        }
        private void Update()
        {
            if(health!=null&&health.IsDefeated){StopAllCoroutines();Restore();enabled=false;}
        }
        private void OnGUI()
        {
            if(player==null||!enabled||GameFlowUI.IsApplicationMenuOpen||PlayerInventoryUI.IsOpen)return;
            QuestNavigation.Draw(objective,step==3&&firstTrash!=null?firstTrash.transform.position:step==4&&practice!=null?practice.transform.position:player.transform.position,art);
        }
        private void Restore(){foreach(var host in suspended)if(host!=null)host.SetActive(true);suspended.Clear();if(active==this)active=null;}
        private void OnDisable()=>Restore();
        private void OnDestroy()=>Restore();
    }
}
