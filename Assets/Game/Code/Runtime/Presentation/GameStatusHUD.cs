using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    // Presentation only: optional home health, existing objectives/resources/equipment remain authoritative.
    public sealed class GameStatusHUD : MonoBehaviour
    {
        private static GameStatusHUD instance;
        private PlayerMovement2D player;
        private PlayerHealth2D health;
        private TargetHealth2D bossHealth;
        private const float CombatPanelWidth=248f;
        private const float HudMargin=12f;
        private GUIStyle combatNumberStyle,combatBarStyle;
        private GUIStyle bossTitleStyle,bossMarkerStyle;
        private CleanupProgress2D cleanup;
        private HomeBusStop2D bus;
        private PrototypeRunState state;
        private GUIStyle homeCounterStyle,homeQuestStyle;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()=>instance=null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap(){if(instance==null)new GameObject("Game Status HUD").AddComponent<GameStatusHUD>();}
        private void Awake()
        {
            if(instance!=null&&instance!=this){Destroy(gameObject);return;}
            instance=this;DontDestroyOnLoad(gameObject);SceneManager.sceneLoaded+=Loaded;
        }
        private void Loaded(Scene scene,LoadSceneMode mode)
        {
            player=SceneReferences.Find<PlayerMovement2D>();
            health=player!=null?player.GetComponent<PlayerHealth2D>():null;
            var boss=SceneReferences.Find<BossEnemy2D>(scene);
            bossHealth=boss!=null?boss.GetComponent<TargetHealth2D>():null;
            cleanup=player!=null?player.GetComponent<CleanupProgress2D>():null;
            bus=SceneReferences.Find<HomeBusStop2D>();state=PrototypeRunState.GetOrCreate();
        }
        private void OnDestroy(){SceneManager.sceneLoaded-=Loaded;if(instance==this)instance=null;}
        private void OnGUI()
        {
            if(player==null||state==null||GameFlowUI.IsBlockingGameplay||Time.timeScale<=0||(bus!=null&&bus.IsMenuOpen))return;
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                GUI.color=Color.white;GUI.depth=0;
                if(player.gameObject.scene.name=="HCMUTHome")
                {
                    DrawHome();return;
                }
                DrawCombat();
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
        private void DrawHome()
        {
            // All home information uses this single stack; combat-map HUD remains separate.
            GUI.matrix=Matrix4x4.identity;
            float scale=Mathf.Clamp(Mathf.Min(Screen.width/960f,Screen.height/720f),.65f,1.15f);
            float x=12*scale,y=12*scale,w=Mathf.Min(260*scale,Screen.width-24*scale);
            var counters=new Rect(x,y,w,68*scale);PixelUITheme.Panel(counters);
            if(homeCounterStyle==null)homeCounterStyle=new GUIStyle(PixelUITheme.Label(16,true));
            homeCounterStyle.fontSize=Mathf.RoundToInt(16*scale);
            float icon=20*scale;
            HudArt.Draw(new Rect(x+10*scale,y+9*scale,icon,icon),HudArt.Icon.Points);
            GameLocalization.Label(new Rect(x+38*scale,y+7*scale,w-48*scale,25*scale),"Recycling points  "+state.CleanupPoints,homeCounterStyle);
            HudArt.Draw(new Rect(x+10*scale,y+37*scale,icon,icon),HudArt.Icon.Bag);
            GameLocalization.Label(new Rect(x+38*scale,y+35*scale,w-48*scale,25*scale),"Trash to recycle  "+state.UnsortedCount,homeCounterStyle);

            if(homeQuestStyle==null){homeQuestStyle=new GUIStyle(PixelUITheme.Label(15));homeQuestStyle.wordWrap=true;}
            homeQuestStyle.fontSize=Mathf.RoundToInt(15*scale);
            string objective=QuestOneHome2D.Active!=null?QuestOneHome2D.Active.CurrentObjective:
                state.BossDefeated?"Campaign complete. Keep recycling!":
                state.Map2Completed?"Prepare for the final boss, then take the bus.":
                state.Map1Completed?"Take the bus to Map 2.":"Take the bus to Map 1.";
            float textHeight=Mathf.Max(55*scale,homeQuestStyle.CalcHeight(new GUIContent(GameLocalization.Resolve(objective)),w-20*scale));
            var quest=new Rect(x,counters.yMax+8*scale,w,textHeight+39*scale);PixelUITheme.Panel(quest);
            GameLocalization.Label(new Rect(quest.x+10*scale,quest.y+7*scale,quest.width-20*scale,22*scale),QuestThreeHome2D.ParallelQuestsAvailable?"QUESTS":"QUEST",PixelUITheme.Label(Mathf.RoundToInt(15*scale),true));
            GameLocalization.Label(new Rect(quest.x+10*scale,quest.y+31*scale,quest.width-20*scale,textHeight),objective,homeQuestStyle);
        }
        private void DrawCombat()
        {
            GUI.matrix=Matrix4x4.identity;
            float scale=Mathf.Clamp(Mathf.Min(Screen.width/960f,Screen.height/720f),.65f,1.15f);
            float x=HudMargin*scale,y=HudMargin*scale,w=Mathf.Min(CombatPanelWidth*scale,Screen.width-2*HudMargin*scale);
            PixelUITheme.Panel(new Rect(x,y,w,148*scale));
            if(combatNumberStyle==null)combatNumberStyle=new GUIStyle(PixelUITheme.Label(17,true));
            if(combatBarStyle==null)combatBarStyle=new GUIStyle(PixelUITheme.Label(13,true,TextAnchor.MiddleCenter));
            combatNumberStyle.fontSize=Mathf.RoundToInt(17*scale);combatBarStyle.fontSize=Mathf.RoundToInt(13*scale);
            int maximum=health!=null?health.MaximumHealth:5+state.MaximumHealthBonus;
            int current=health!=null?health.CurrentHealth:maximum;
            DrawCombatBar(x,y+8*scale,w,scale,HudArt.Icon.Heart,current,maximum,new Color(.85f,.18f,.22f));
            DrawCombatBar(x,y+44*scale,w,scale,state.EquippedArmorRemaining>0?HudArt.Icon.Shield:HudArt.Icon.EmptyShield,
                state.EquippedArmorRemaining,state.EquippedArmorCapacity,new Color(.26f,.57f,.76f));
            bool bossEncounter=bossHealth!=null;
            int enemies=cleanup!=null?cleanup.RemainingEnemies:bossEncounter&&bossHealth.CurrentHealth>0?1:0;
            int totalEnemies=cleanup!=null?cleanup.TotalEnemies:bossEncounter?1:0;
            HudArt.Draw(new Rect(x+10*scale,y+81*scale,24*scale,24*scale),HudArt.Icon.Enemy);
            GameLocalization.Label(new Rect(x+44*scale,y+79*scale,w-54*scale,28*scale),enemies+" / "+totalEnemies,combatNumberStyle);
            HudArt.Draw(new Rect(x+10*scale,y+113*scale,24*scale,24*scale),HudArt.Icon.Bag);
            GameLocalization.Label(new Rect(x+44*scale,y+111*scale,w-54*scale,28*scale),
                (cleanup!=null?cleanup.RemainingCount:0)+" / "+(cleanup!=null?cleanup.TotalCount:0),combatNumberStyle);
            if(bossEncounter&&bossHealth.CurrentHealth>0)
                DrawBossBar(Screen.width,scale);
        }
        private static Rect BossPanelRect(float screenWidth,float scale)
        {
            // Reserve the wider side HUD on both sides to keep the bar centered.
            float side=(CombatPanelWidth+2*HudMargin)*scale;
            float width=Mathf.Min(416*scale,screenWidth-2*side);
            // Stack beneath the side HUDs when a narrow window has no room between them.
            if(width<220*scale)
                return new Rect(screenWidth*.1f,224*scale,screenWidth*.8f,72*scale);
            return new Rect((screenWidth-width)*.5f,HudMargin*scale,width,72*scale);
        }
        private void DrawBossBar(float screenWidth,float scale)
        {
            Rect panel=BossPanelRect(screenWidth,scale);
            PixelUITheme.Panel(panel);
            if(bossTitleStyle==null)bossTitleStyle=PixelUITheme.Label(16,true,TextAnchor.MiddleCenter);
            if(bossMarkerStyle==null)bossMarkerStyle=PixelUITheme.Label(12,true,TextAnchor.MiddleCenter);
            bossTitleStyle.fontSize=Mathf.RoundToInt(16*scale);
            bossMarkerStyle.fontSize=Mathf.RoundToInt(12*scale);
            var title=new Rect(panel.x+8*scale,panel.y+5*scale,panel.width-16*scale,22*scale);
            int current=bossHealth.CurrentHealth,maximum=bossHealth.MaximumHealth;
            GameLocalization.Label(title,"Scrap Overlord  ·  "+current+" / "+maximum,bossTitleStyle);
            var bar=new Rect(title.x,panel.y+29*scale,title.width,20*scale);
            HudArt.Bar(bar,current/(float)maximum,new Color32(180,48,65,255));
            DrawBossMarker(bar,BossReinforcements2D.RangedWaveHealthFraction,"Ranged",scale);
            DrawBossMarker(bar,BossEnemy2D.LaserPhaseHealthFraction,"Laser",scale);
            DrawBossMarker(bar,BossReinforcements2D.MeleeWaveHealthFraction,"Melee",scale);
        }
        private void DrawBossMarker(Rect bar,float fraction,string label,float scale)
        {
            float x=Mathf.Lerp(bar.x+4,bar.xMax-4,fraction);
            float thickness=Mathf.Max(1,Mathf.Round(scale));
            PixelUITheme.Fill(new Rect(x-thickness*1.5f,bar.y+3,thickness*3,bar.height-6),PixelUITheme.Ink);
            PixelUITheme.Fill(new Rect(x-thickness*.5f,bar.y+3,thickness,bar.height-6),new Color32(255,236,169,255));
            float width=(bar.width-8)*.25f;
            GameLocalization.Label(new Rect(x-width*.5f,bar.yMax+scale,width,16*scale),label,bossMarkerStyle);
        }
        private void DrawCombatBar(float x,float y,float width,float scale,HudArt.Icon icon,int value,int maximum,Color fill)
        {
            HudArt.Draw(new Rect(x+10*scale,y,24*scale,26*scale),icon);
            var bar=new Rect(x+44*scale,y+3*scale,width-54*scale,21*scale);
            HudArt.Bar(bar,maximum>0?value/(float)maximum:0,fill);
            GameLocalization.Label(bar,value+" / "+maximum,combatBarStyle);
        }
    }
}
