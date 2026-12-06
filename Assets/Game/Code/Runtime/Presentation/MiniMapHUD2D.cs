using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace RecycleKnight.Prototype
{
    // Schematic terrain and markers rendered without a second scene camera.
    public sealed class MiniMapHUD2D : MonoBehaviour
    {
        private static MiniMapHUD2D instance;
        private Scene scene;
        private PlayerMovement2D player;
        private Rect world;
        private Texture2D terrain;
        private static readonly Color32 MarkerOutline=new Color32(31,48,55,255);
        private readonly List<StationGuideNPC2D> guides=new List<StationGuideNPC2D>();
        private readonly List<TargetHealth2D> enemies=new List<TargetHealth2D>();
        private AcidPool2D[] pools=new AcidPool2D[0];
        private HomeStation2D recycling;
        private CraftingStation2D crafting;
        private MagicalTree2D tree;
        private HomeBusStop2D bus;
        private float refreshAt;
        private string hovered;
        private bool home;
        private int lastDrawnFrame=-1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()=>instance=null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if(instance==null)new GameObject("Minimap HUD").AddComponent<MiniMapHUD2D>();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeFirstScene()
        {
            Bootstrap();
            var active=SceneManager.GetActiveScene();
            if(instance.scene!=active)instance.Loaded(active,LoadSceneMode.Single);
        }
        private void Awake()
        {
            if(instance!=null&&instance!=this){Destroy(gameObject);return;}
            instance=this;DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded+=Loaded;
        }
        private void Loaded(Scene loaded,LoadSceneMode mode)
        {
            if(mode==LoadSceneMode.Additive)return;
            StopAllCoroutines();Clear();scene=loaded;
            StartCoroutine(Initialize());
        }
        private IEnumerator Initialize()
        {
            // Allow scene/runtime builders to finish before taking the static geometry snapshot.
            yield return null;
            var map=FindInScene<ProceduralCleanupMap2D>();
            var arena=FindInScene<BossArena2D>();
            home=scene.name=="HCMUTHome"||FindInScene<CampusBuildingVisual>()!=null;
            // Preview scenes carry the same gameplay components under different names.
            if(!home&&map==null&&arena==null)yield break;
            float deadline=Time.realtimeSinceStartup+5f;
            while(scene.isLoaded&&(player=FindInScene<PlayerMovement2D>())==null&&Time.realtimeSinceStartup<deadline)
                yield return null;
            if(player==null||!scene.isLoaded)yield break;
            world=home?CampusMap2D.WorldBounds:arena!=null?
                arena.Bounds:
                new Rect(-18,-14,36,28);
            if(home)BuildHome();
            else if(arena!=null)BuildArena();
            else
            {
                while(map!=null&&map.Layout==null&&scene.isLoaded)yield return null;
                if(!scene.isLoaded)yield break;
                BuildCleanup(map);
            }
            RefreshActors();
        }
        private T FindInScene<T>() where T:Component
        {
            return SceneReferences.Find<T>(scene);
        }
        private void Update()
        {
            if(terrain!=null&&Time.unscaledTime>=refreshAt)RefreshActors();
        }
        private void RefreshActors()
        {
            refreshAt=Time.unscaledTime+.25f;
            enemies.Clear();
            foreach(var enemy in SceneActors.Enemies)
                if(enemy!=null&&enemy.gameObject.scene==scene)enemies.Add(enemy);
            if(!home)return;
            guides.Clear();
            foreach(var guide in SceneActors.Guides)
                if(guide!=null&&guide.gameObject.scene==scene)guides.Add(guide);
            recycling=FindInScene<HomeStation2D>();crafting=FindInScene<CraftingStation2D>();
            tree=FindInScene<MagicalTree2D>();bus=FindInScene<HomeBusStop2D>();
        }
        private Texture2D NewTexture(int width,int height)
        {
            return new Texture2D(width,height,TextureFormat.RGBA32,false)
                {name="Schematic minimap",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        }
        private void BuildHome()
        {
            terrain=NewTexture(256,210);
            var maps=new List<(Tilemap map, Color32 color, int order, bool pitch)>();
            var lawn=new Color32(126,170,104,255);
            foreach(var map in FindObjectsByType<Tilemap>())
            {
                var renderer=map.GetComponent<TilemapRenderer>();
                if(map.gameObject.scene!=scene||renderer==null||!renderer.enabled)continue;
                string name=map.name.ToLowerInvariant();
                bool pitch=name.Contains("turf");
                Color32 color;
                if(name.Contains("road"))color=new Color32(84,92,104,255);
                else if(name.Contains("paving"))color=new Color32(212,194,152,255);
                else if(pitch)color=new Color32(60,124,68,255);
                else if(name.Contains("lawn"))color=lawn;
                else continue;
                maps.Add((map,color,renderer.sortingOrder,pitch));
            }
            maps.Sort((a,b)=>a.order.CompareTo(b.order));
            int fieldLeft=terrain.width,fieldRight=-1,fieldBottom=terrain.height,fieldTop=-1;
            for(int y=0;y<terrain.height;y++)for(int x=0;x<terrain.width;x++)
            {
                Vector2 point=new Vector2(world.xMin+(x+.5f)*world.width/terrain.width,world.yMin+(y+.5f)*world.height/terrain.height);
                Color32 color=lawn;
                bool pitch=false;
                foreach(var layer in maps)
                {
                    if(!layer.map.HasTile(layer.map.WorldToCell(point)))continue;
                    color=layer.color;
                    pitch=layer.pitch;
                }
                if(pitch)
                {
                    fieldLeft=Mathf.Min(fieldLeft,x);fieldRight=Mathf.Max(fieldRight,x);
                    fieldBottom=Mathf.Min(fieldBottom,y);fieldTop=Mathf.Max(fieldTop,y);
                }
                terrain.SetPixel(x,y,color);
            }
            if(fieldRight-fieldLeft>6 && fieldTop-fieldBottom>6)
            {
                var line=new Color32(224,238,214,255);
                int centerX=(fieldLeft+fieldRight)/2,centerY=(fieldBottom+fieldTop)/2;
                float radius=(fieldTop-fieldBottom)*.19f;
                for(int y=fieldBottom+3;y<=fieldTop-3;y++)
                for(int x=fieldLeft+3;x<=fieldRight-3;x++)
                {
                    float distance=Vector2.Distance(new Vector2(x,y),new Vector2(centerX,centerY));
                    if(x==fieldLeft+3||x==fieldRight-3||x==centerX||
                       y==fieldBottom+3||y==fieldTop-3||Mathf.Abs(distance-radius)<.55f)
                        terrain.SetPixel(x,y,line);
                }
            }
            // Use authored physical footprints, preserving connected/U/T-shaped buildings.
            var footprints=new List<Rect>();
            foreach(var building in FindObjectsByType<CampusBuildingVisual>())
            {
                if(building.gameObject.scene!=scene||building.localFootprints==null)continue;
                foreach(var footprint in building.localFootprints)
                {
                    Vector3 a=building.transform.TransformPoint(new Vector3(footprint.xMin,footprint.yMin));
                    Vector3 b=building.transform.TransformPoint(new Vector3(footprint.xMax,footprint.yMax));
                    footprints.Add(Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y)));
                }
            }
            float edge=world.width/terrain.width;
            foreach(var footprint in footprints)
                Paint(Rect.MinMaxRect(footprint.xMin-edge,footprint.yMin-edge*2,footprint.xMax+edge*2,footprint.yMax+edge),new Color32(34,46,52,255));
            foreach(var footprint in footprints)
                Paint(footprint,new Color32(232,228,214,255));
            terrain.Apply(false,false);
        }
        private void BuildCleanup(ProceduralCleanupMap2D map)
        {
            terrain=NewTexture(ProceduralCleanupLayout.Width,ProceduralCleanupLayout.Height);
            for(int y=0;y<terrain.height;y++)for(int x=0;x<terrain.width;x++)
                terrain.SetPixel(x,y,map!=null&&map.Layout!=null&&map.Layout.Walk[x,y]?
                    new Color32(198,176,124,255):new Color32(62,82,58,255));
            terrain.Apply(false,false);pools=FindObjectsByType<AcidPool2D>();
        }
        private void BuildArena()
        {
            terrain=NewTexture(48,48);
            for(int y=0;y<48;y++)for(int x=0;x<48;x++)terrain.SetPixel(x,y,
                x==0||x==47||y==0||y==47?new Color32(70,74,62,255):new Color32(176,156,118,255));
            terrain.Apply(false,false);
        }
        private void Paint(Rect bounds,Color color)
        {
            int left=Mathf.Clamp(Mathf.FloorToInt((bounds.xMin-world.xMin)/world.width*terrain.width),0,terrain.width);
            int right=Mathf.Clamp(Mathf.CeilToInt((bounds.xMax-world.xMin)/world.width*terrain.width),0,terrain.width);
            int bottom=Mathf.Clamp(Mathf.FloorToInt((bounds.yMin-world.yMin)/world.height*terrain.height),0,terrain.height);
            int top=Mathf.Clamp(Mathf.CeilToInt((bounds.yMax-world.yMin)/world.height*terrain.height),0,terrain.height);
            for(int y=bottom;y<top;y++)for(int x=left;x<right;x++)terrain.SetPixel(x,y,color);
        }
        private Vector2 MapPoint(Rect area,Vector2 point)=>new Vector2(
            Mathf.Lerp(area.xMin,area.xMax,Mathf.InverseLerp(world.xMin,world.xMax,point.x)),
            Mathf.Lerp(area.yMax,area.yMin,Mathf.InverseLerp(world.yMin,world.yMax,point.y)));
        private void DrawMarker(Rect area,Vector2 position,float size,string label,Color color,
            bool round=false,Vector2 offset=default)
        {
            Vector2 centre=MapPoint(area,position)+offset;
            centre.x=Mathf.Clamp(centre.x,area.xMin+size/2,area.xMax-size/2);
            centre.y=Mathf.Clamp(centre.y,area.yMin+size/2,area.yMax-size/2);
            var rect=new Rect(centre.x-size/2,centre.y-size/2,size,size);
            if(rect.Contains(Event.current.mousePosition))hovered=label;
            FillMarker(rect,MarkerOutline,round);
            FillMarker(new Rect(rect.x+1,rect.y+1,size-2,size-2),color,round);
        }
        private static void FillMarker(Rect rect,Color color,bool round)
        {
            color.a*=PixelUITheme.Opacity;
            if(round)GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0f,color,0f,rect.width/2);
            else PixelUITheme.Fill(rect,color);
        }
        private void OnGUI()
        {
            if(player==null||terrain==null||!scene.isLoaded||GameFlowUI.IsBlockingGameplay||Time.timeScale<=0||
                (bus!=null&&bus.IsMenuOpen)||(recycling!=null&&recycling.IsOpen))return;
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                float scale=Mathf.Max(.01f,Mathf.Min(Screen.width/960f,Screen.height/720f));
                GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);GUI.color=Color.white;GUI.depth=-5;
                var frame=new Rect(Screen.width/scale-238,12,226,238);
                HudOcclusion.Apply(HudOcclusion.Alpha("minimap",HudOcclusion.Scaled(frame,scale),player.transform));
                HudSkin.Panel(frame,1f);
                HudSkin.Label(new Rect(frame.x+14,frame.y+9,120,18),"MAP",13,HudSkin.Accent,true);
                HudArt.Draw(new Rect(frame.xMax-32,frame.y+8,18,18),HudArt.Icon.Compass);
                var inset=new Rect(frame.x+16,frame.y+34,frame.width-32,frame.height-34-32);
                HudSkin.Notched(inset,2,HudSkin.Border);
                HudSkin.Box(new Rect(inset.x+2,inset.y+2,inset.width-4,inset.height-4),new Color32(12,22,26,255));
                var room=new Rect(inset.x+9,inset.y+9,inset.width-18,inset.height-18);
                float fit=Mathf.Min(room.width/world.width,room.height/world.height);
                var area=new Rect(room.center.x-world.width*fit/2,room.center.y-world.height*fit/2,world.width*fit,world.height*fit);
                GUI.DrawTexture(area,terrain,ScaleMode.StretchToFill);hovered=null;
                foreach(var pool in pools)
                {
                    if(pool==null||pool.gameObject.scene!=scene)continue;
                    DrawMarker(area,pool.transform.position,6,"Water",
                        Color.Lerp(new Color(.5f,.65f,.15f),new Color(.2f,.65f,.85f),pool.Progress),round:true);
                }
                if(home)DrawHome(area);
                else foreach(var enemy in enemies)
                {
                    if(enemy==null||!enemy.isActiveAndEnabled||enemy.CurrentHealth<=0||enemy.gameObject.scene!=scene)continue;
                    bool boss=enemy.GetComponent<BossEnemy2D>()!=null;
                    bool ranged=enemy.GetComponent<RangedEnemy2D>()!=null;
                    DrawMarker(area,enemy.transform.position,boss?13:8,boss?"Boss":ranged?"Ranged monster":"Melee monster",
                        boss?new Color32(166,54,104,255):ranged?new Color32(246,156,87,255):new Color32(232,99,95,255),
                        round:!boss&&!ranged);
                }
                DrawPlayer(area);
                DrawCompass(inset);
                bool tip=hovered!=null;
                HudSkin.Label(new Rect(frame.x+10,frame.yMax-28,frame.width-20,20),tip?hovered:LocationName,12,
                    tip?HudSkin.Text:HudSkin.TextDim,tip,TextAnchor.MiddleCenter);
                if(Event.current.type==EventType.Repaint)lastDrawnFrame=Time.frameCount;
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;PixelUITheme.Opacity=1f;}
        }
        private string LocationName=>home?"HCMUT campus":scene.name=="PrototypeMap"?"Map 1":
            scene.name=="PrototypeMap2"?"Map 2":scene.name=="FinalBoss"?"Boss arena":"";
        // Facing arrow with a soft pulse so the player is easy to spot.
        private void DrawPlayer(Rect area)
        {
            Vector2 centre=MapPoint(area,player.transform.position);
            centre.x=Mathf.Clamp(centre.x,area.xMin+4,area.xMax-4);centre.y=Mathf.Clamp(centre.y,area.yMin+4,area.yMax-4);
            float pulse=Mathf.Repeat(Time.unscaledTime,1.4f)/1.4f,radius=6+9*pulse;
            HudSkin.Circle(new Rect(centre.x-radius,centre.y-radius,radius*2,radius*2),new Color(.35f,.92f,.98f,.5f*(1-pulse)));
            var facing=player.FacingDirection.sqrMagnitude>.001f?player.FacingDirection:Vector2.down;
            var marker=new Rect(centre.x-8,centre.y-8,16,16);
            if(marker.Contains(Event.current.mousePosition))hovered="You";
            // RotateAroundPivot takes its pivot in screen pixels, but this HUD draws under a scaled matrix.
            // Rotate in unscaled screen space so the arrow stays on its minimap position at every resolution.
            var matrix=GUI.matrix;
            float k=matrix.m00;
            var screenCentre=new Vector2(centre.x*k,centre.y*k);
            GUI.matrix=Matrix4x4.identity;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(facing.x,facing.y)*Mathf.Rad2Deg,screenCentre);
            GUI.DrawTexture(new Rect(screenCentre.x-8*k,screenCentre.y-8*k,16*k,16*k),HudSkin.Arrow,ScaleMode.StretchToFill,true);
            GUI.matrix=matrix;
        }
        // Four compass points on the map border; north is highlighted.
        private static void DrawCompass(Rect inset)
        {
            CompassPoint(new Vector2(inset.center.x,inset.yMin),"N",true);
            CompassPoint(new Vector2(inset.xMax,inset.center.y),"E",false);
            CompassPoint(new Vector2(inset.center.x,inset.yMax),"S",false);
            CompassPoint(new Vector2(inset.xMin,inset.center.y),"W",false);
        }
        private static void CompassPoint(Vector2 centre,string letter,bool north)
        {
            var badge=new Rect(centre.x-9,centre.y-9,18,18);
            HudSkin.Circle(badge,HudSkin.Border);
            HudSkin.Circle(new Rect(badge.x+1,badge.y+1,16,16),north?(Color)new Color32(206,64,64,255):HudSkin.BadgeFill);
            HudSkin.Label(new Rect(badge.x,badge.y,badge.width,badge.height-1),letter,10,north?Color.white:HudSkin.TextDim,true,TextAnchor.MiddleCenter);
        }
        private void DrawHome(Rect area)
        {
            if(recycling!=null)DrawMarker(area,recycling.transform.position,9,"Recycling",new Color32(93,206,134,255));
            if(tree!=null)DrawMarker(area,tree.transform.position,9,"Magical tree",new Color32(255,202,90,255));
            if(crafting!=null)DrawMarker(area,crafting.transform.position,9,"Crafting",new Color32(190,149,231,255));
            if(bus!=null)DrawMarker(area,bus.transform.position,9,"Bus stop",new Color32(108,160,240,255));
            foreach(var guide in guides)
            {
                if(guide==null||guide.gameObject.scene!=scene)continue;
                string name=guide.role==StationGuideNPC2D.GuideRole.Recycling?"An":guide.role==StationGuideNPC2D.GuideRole.Tree?"Bình":"Châu";
                var offset=guide.role==StationGuideNPC2D.GuideRole.Recycling?new Vector2(-6,0):new Vector2(6,4);
                DrawMarker(area,guide.transform.position,7,name,new Color32(249,246,232,255),round:true,offset:offset);
            }
        }
        private void Clear()
        {
            player=null;guides.Clear();enemies.Clear();pools=new AcidPool2D[0];
            lastDrawnFrame=-1;
            recycling=null;crafting=null;tree=null;bus=null;
            if(terrain!=null)Destroy(terrain);terrain=null;
        }
        private void OnDestroy()
        {
            SceneManager.sceneLoaded-=Loaded;Clear();if(instance==this)instance=null;
        }
    }
}
