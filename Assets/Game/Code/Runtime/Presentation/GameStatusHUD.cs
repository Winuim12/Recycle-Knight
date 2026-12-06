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
        private const float CombatPanelWidth=300f,HomePanelWidth=256f;
        private const float HudMargin=12f;
        private CleanupProgress2D cleanup;
        private HomeBusStop2D bus;
        private PrototypeRunState state;
        private float overheadTrail=1f,overheadTrailHold;
        private PlayerAcidExposure2D acid;
        private static readonly Color PoisonColor=new Color32(118,214,82,255);
        private struct DamageNumber{public int amount;public bool poison;public float time,drift;}
        private readonly System.Collections.Generic.List<DamageNumber> damageNumbers=new System.Collections.Generic.List<DamageNumber>();
        private float lastHurtSeen=float.NegativeInfinity;
        private int overheadLast=-1;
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
            overheadLast=-1;overheadTrail=1f;damageNumbers.Clear();
            acid=player!=null?player.GetComponent<PlayerAcidExposure2D>():null;
            lastHurtSeen=health!=null?health.LastHurtTime:float.NegativeInfinity;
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
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;PixelUITheme.Opacity=1f;}
        }
        private static float HudScale=>Mathf.Clamp(Mathf.Min(Screen.width/960f,Screen.height/720f),.65f,1.15f);
        private void DrawHome()
        {
            // All home information uses this single stack; combat-map HUD remains separate.
            GUI.matrix=Matrix4x4.identity;
            float s=HudScale;
            float x=HudMargin*s,y=HudMargin*s,w=Mathf.Min(HomePanelWidth*s,Screen.width-2*HudMargin*s);
            var stats=new Rect(x,y,w,84*s);
            HudOcclusion.Apply(HudOcclusion.Alpha("home-counters",stats,player.transform));
            HudSkin.Panel(stats,s);
            StatRow(new Rect(x,y+9*s,w,32*s),HudArt.Icon.Points,"Recycling points",state.CleanupPoints.ToString(),HudSkin.Gold,s);
            HudSkin.Divider(new Rect(x+14*s,y+45*s,w-28*s,0),s);
            StatRow(new Rect(x,y+47*s,w,32*s),HudArt.Icon.Bag,"Trash to recycle",state.UnsortedCount.ToString(),HudSkin.Text,s);

            string objective=QuestOneHome2D.Active!=null?QuestOneHome2D.Active.CurrentObjective:
                state.BossDefeated?"Campaign complete. Keep recycling!":
                state.Map2Completed?"Prepare for the final boss, then take the bus.":
                state.Map1Completed?"Take the bus to Map 2.":"Take the bus to Map 1.";
            // Each objective line becomes its own bullet.
            var lines=GameLocalization.Resolve(objective??"").Split('\n');
            float textWidth=w-42*s,size=14*s,gap=5*s,bodyHeight=0;
            var heights=new float[lines.Length];
            for(int i=0;i<lines.Length;i++){heights[i]=Mathf.Max(18*s,HudSkin.TextHeight(lines[i],textWidth,size));bodyHeight+=heights[i]+(i>0?gap:0);}
            var quest=new Rect(x,stats.yMax+8*s,w,bodyHeight+48*s);
            HudOcclusion.Apply(HudOcclusion.Alpha("home-quest",quest,player.transform));
            HudSkin.Panel(quest,s);
            HudArt.Draw(new Rect(quest.x+13*s,quest.y+10*s,18*s,18*s),HudArt.Icon.Compass);
            HudSkin.Label(new Rect(quest.x+37*s,quest.y+9*s,quest.width-50*s,20*s),
                QuestThreeHome2D.ParallelQuestsAvailable?"QUESTS":"QUEST",13*s,HudSkin.Accent,true,TextAnchor.MiddleLeft,false,s);
            float lineY=quest.y+36*s;
            for(int i=0;i<lines.Length;i++)
            {
                HudSkin.Notched(new Rect(quest.x+16*s,lineY+size*.5f-1*s,6*s,6*s),Mathf.Max(1f,Mathf.Round(s)),HudSkin.Accent);
                HudSkin.Label(new Rect(quest.x+30*s,lineY,textWidth,heights[i]),lines[i],size,HudSkin.Text,false,TextAnchor.UpperLeft,true,s);
                lineY+=heights[i]+gap;
            }
            HudOcclusion.Clear();
        }
        private static void StatRow(Rect r,HudArt.Icon icon,string label,string value,Color valueColor,float s)
        {
            HudSkin.Badge(new Rect(r.x+12*s,r.y+3*s,26*s,26*s),icon,s);
            HudSkin.Label(new Rect(r.x+46*s,r.y,r.width-130*s,r.height),label,14*s,HudSkin.TextDim,false,TextAnchor.MiddleLeft,false,s);
            HudSkin.Label(new Rect(r.xMax-96*s,r.y,82*s,r.height),value,20*s,valueColor,true,TextAnchor.MiddleRight,false,s);
        }
        private void DrawCombat()
        {
            GUI.matrix=Matrix4x4.identity;
            float s=HudScale,scale=s;
            float x=HudMargin*s,y=HudMargin*s,w=Mathf.Min(CombatPanelWidth*s,Screen.width-2*HudMargin*s);
            // Larger combat card: 32px badges, 24px bars with bigger numbers, and 20px counters.
            var panel=new Rect(x,y,w,150*s);
            HudOcclusion.Apply(HudOcclusion.Alpha("combat-stats",panel,player.transform));
            HudSkin.Panel(panel,s);
            int maximum=health!=null?health.MaximumHealth:5+state.MaximumHealthBonus;
            int current=health!=null?health.CurrentHealth:maximum;
            BarRow(x,y+14*s,w,s,HudArt.Icon.Heart,current,maximum,Poisoned?PoisonColor:HudSkin.Health);
            BarRow(x,y+54*s,w,s,state.EquippedArmorRemaining>0?HudArt.Icon.Shield:HudArt.Icon.EmptyShield,
                state.EquippedArmorRemaining,state.EquippedArmorCapacity,HudSkin.Armor);
            HudSkin.Divider(new Rect(x+14*s,y+97*s,w-28*s,0),s);
            bool bossEncounter=bossHealth!=null;
            int enemies=cleanup!=null?cleanup.RemainingEnemies:bossEncounter&&bossHealth.CurrentHealth>0?1:0;
            int totalEnemies=cleanup!=null?cleanup.TotalEnemies:bossEncounter?1:0;
            float half=(w-28*s)*.5f;
            CounterChip(new Rect(x+14*s,y+104*s,half,36*s),HudArt.Icon.Enemy,"Monsters",enemies+" / "+totalEnemies,s);
            CounterChip(new Rect(x+14*s+half,y+104*s,half,36*s),HudArt.Icon.Bag,"Trash",
                (cleanup!=null?cleanup.RemainingCount:0)+" / "+(cleanup!=null?cleanup.TotalCount:0),s);
            if(bossEncounter&&bossHealth.CurrentHealth>0)
            {
                HudOcclusion.Apply(HudOcclusion.Alpha("boss-health",BossPanelRect(Screen.width,scale),player.transform));
                DrawBossBar(Screen.width,scale);
            }
            HudOcclusion.Clear();
            // Drawn last so it stays readable; the corner panel keeps the exact numbers.
            DrawOverheadHealth(current,maximum,scale);
        }
        private static void BarRow(float x,float y,float width,float s,HudArt.Icon icon,int value,int maximum,Color fill)
        {
            HudSkin.Badge(new Rect(x+14*s,y,32*s,32*s),icon,s);
            HudSkin.Bar(new Rect(x+56*s,y+4*s,width-72*s,24*s),maximum>0?value/(float)maximum:0,fill,s,
                value+" / "+maximum,maximum>0&&maximum<=12?maximum:10);
        }
        private static void CounterChip(Rect r,HudArt.Icon icon,string caption,string value,float s)
        {
            HudSkin.Badge(new Rect(r.x,r.y+2*s,32*s,32*s),icon,s);
            HudSkin.Label(new Rect(r.x+40*s,r.y-1*s,r.width-42*s,15*s),caption,13*s,HudSkin.TextDim,false,TextAnchor.UpperLeft,false,s);
            HudSkin.Label(new Rect(r.x+40*s,r.y+14*s,r.width-42*s,22*s),value,20*s,HudSkin.Text,true,TextAnchor.MiddleLeft,false,s);
        }
        private bool Poisoned=>acid!=null&&acid.IsPoisoned;
        private void DrawOverheadHealth(int current,int maximum,float scale)
        {
            DrawDamageNumbers(scale);
            var camera=Camera.main;
            if(camera==null||maximum<=0||(health!=null&&health.IsDefeated))return;
            float fraction=Mathf.Clamp01(current/(float)maximum);
            // A short pale trail shows how much health the last hit removed.
            if(overheadLast<0||current>overheadLast)overheadTrail=fraction;
            else if(current<overheadLast)overheadTrailHold=Time.unscaledTime+.35f;
            overheadLast=current;
            if(Event.current.type==EventType.Repaint&&Time.unscaledTime>=overheadTrailHold)
                overheadTrail=Mathf.MoveTowards(overheadTrail,fraction,.8f*Time.unscaledDeltaTime);
            overheadTrail=Mathf.Max(overheadTrail,fraction);
            Vector3 head=camera.WorldToScreenPoint(player.transform.TransformPoint(new Vector3(0f,.8f,0f)));
            if(head.z<0f)return;
            float width=Mathf.Round(48*scale),height=Mathf.Max(5f,Mathf.Round(7*scale)),border=Mathf.Max(1f,Mathf.Round(scale));
            float left=Mathf.Round(head.x-width*.5f),top=Mathf.Round(Screen.height-head.y-height-4*scale);
            PixelUITheme.Fill(new Rect(left-border,top-border,width+border*2,height+border*2),HudSkin.Border);
            PixelUITheme.Fill(new Rect(left,top,width,height),HudSkin.Track);
            if(overheadTrail>fraction)
                PixelUITheme.Fill(new Rect(left+width*fraction,top,width*(overheadTrail-fraction),height),new Color32(255,214,150,255));
            if(fraction<=0f)return;
            var fill=new Rect(left,top,Mathf.Max(border,Mathf.Round(width*fraction)),height);
            bool poisoned=Poisoned;
            PixelUITheme.Fill(fill,poisoned?PoisonColor:HudSkin.Health);
            PixelUITheme.Fill(new Rect(fill.x,fill.y,fill.width,border),poisoned?new Color(.75f,1f,.62f):new Color(.97f,.5f,.52f));
            if(poisoned)
            {
                float pulse=.75f+.25f*Mathf.Sin(Time.time*9f);
                HudSkin.Label(new Rect(left-30*scale,top-18*scale,width+60*scale,16*scale),"Poisoned",11*scale,
                    new Color(PoisonColor.r,PoisonColor.g,PoisonColor.b,pulse),true,TextAnchor.MiddleCenter,false,scale);
            }
        }
        // Floating "-N" above the player for every health loss: red for hits, green for poison.
        private void DrawDamageNumbers(float scale)
        {
            var camera=Camera.main;
            if(health!=null&&health.LastHurtTime>lastHurtSeen)
            {
                lastHurtSeen=health.LastHurtTime;
                damageNumbers.Add(new DamageNumber{amount=health.LastHurtAmount,poison=health.LastHurtHazard,time=Time.time,
                    drift=UnityEngine.Random.Range(-10f,10f)});
                if(damageNumbers.Count>6)damageNumbers.RemoveAt(0);
            }
            damageNumbers.RemoveAll(n=>Time.time-n.time>.9f);
            if(camera==null||damageNumbers.Count==0)return;
            Vector3 head=camera.WorldToScreenPoint(player.transform.TransformPoint(new Vector3(0f,.8f,0f)));
            if(head.z<0f)return;
            foreach(var n in damageNumbers)
            {
                float age=(Time.time-n.time)/.9f;
                float rise=(22f+30f*age)*scale,alpha=age<.65f?1f:1f-(age-.65f)/.35f;
                Color c=n.poison?PoisonColor:(Color)new Color32(255,92,88,255);
                c.a=alpha;
                float pop=1f+.35f*Mathf.Max(0f,1f-age*6f);
                var r=new Rect(head.x-40*scale+n.drift*scale,Screen.height-head.y-rise-14*scale,80*scale,22*scale);
                HudSkin.LabelRaw(r,"-"+n.amount,16*scale*pop,c,true,TextAnchor.MiddleCenter,false,scale);
            }
        }
        private static Rect BossPanelRect(float screenWidth,float scale)
        {
            // Reserve the wider side HUD on both sides to keep the bar centered.
            float side=(CombatPanelWidth+2*HudMargin)*scale;
            float width=Mathf.Min(420*scale,screenWidth-2*side);
            // Stack beneath the side HUDs when a narrow window has no room between them.
            if(width<220*scale)
                return new Rect(screenWidth*.1f,236*scale,screenWidth*.8f,80*scale);
            return new Rect((screenWidth-width)*.5f,HudMargin*scale,width,80*scale);
        }
        private void DrawBossBar(float screenWidth,float s)
        {
            Rect panel=BossPanelRect(screenWidth,s);
            HudSkin.Panel(panel,s,false);
            HudSkin.Box(new Rect(panel.x+5*s,panel.y+3*s,panel.width-10*s,2*Mathf.Max(1f,Mathf.Round(s))),new Color32(214,72,88,255));
            int current=bossHealth.CurrentHealth,maximum=bossHealth.MaximumHealth;
            var title=new Rect(panel.x+14*s,panel.y+10*s,panel.width-28*s,20*s);
            HudSkin.Label(title,"Scrap Overlord",15*s,HudSkin.Text,true,TextAnchor.MiddleLeft,false,s);
            HudSkin.Label(title,current+" / "+maximum,14*s,HudSkin.Gold,true,TextAnchor.MiddleRight,false,s);
            var bar=new Rect(title.x,panel.y+34*s,title.width,18*s);
            HudSkin.Bar(bar,current/(float)maximum,new Color32(204,52,74,255),s,null,20);
            DrawBossMarker(bar,BossReinforcements2D.RangedWaveHealthFraction,"Ranged",s);
            DrawBossMarker(bar,BossEnemy2D.LaserPhaseHealthFraction,"Laser",s);
            DrawBossMarker(bar,BossReinforcements2D.MeleeWaveHealthFraction,"Melee",s);
        }
        private static void DrawBossMarker(Rect bar,float fraction,string label,float s)
        {
            float px=Mathf.Max(1f,Mathf.Round(s));
            float x=Mathf.Round(Mathf.Lerp(bar.x+2*px,bar.xMax-2*px,fraction));
            HudSkin.Box(new Rect(x-px*1.5f,bar.y-2*px,px*3,bar.height+4*px),HudSkin.Border);
            HudSkin.Box(new Rect(x-px*.5f,bar.y-px,px,bar.height+2*px),HudSkin.Gold);
            float width=(bar.width-8)*.25f;
            HudSkin.Label(new Rect(x-width*.5f,bar.yMax+3*s,width,14*s),label,11*s,HudSkin.TextDim,false,TextAnchor.UpperCenter,false,s);
        }
    }
}
