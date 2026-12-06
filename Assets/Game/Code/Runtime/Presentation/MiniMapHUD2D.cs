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
        private GUIStyle northStyle,tooltipStyle;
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
            var lawn=new Color32(225,235,218,255);
            foreach(var map in FindObjectsByType<Tilemap>())
            {
                var renderer=map.GetComponent<TilemapRenderer>();
                if(map.gameObject.scene!=scene||renderer==null||!renderer.enabled)continue;
                string name=map.name.ToLowerInvariant();
                bool pitch=name.Contains("turf");
                Color32 color;
                if(name.Contains("road"))color=new Color32(193,203,207,255);
                else if(name.Contains("paving"))color=new Color32(224,209,174,255);
                else if(pitch)color=new Color32(73,117,69,255);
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
                var line=new Color32(237,245,231,255);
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
                Paint(Rect.MinMaxRect(footprint.xMin-edge,footprint.yMin-edge,footprint.xMax+edge,footprint.yMax+edge),new Color32(75,95,103,255));
            foreach(var footprint in footprints)
                Paint(footprint,new Color32(223,228,231,255));
            terrain.Apply(false,false);
        }
        private void BuildCleanup(ProceduralCleanupMap2D map)
        {
            terrain=NewTexture(ProceduralCleanupLayout.Width,ProceduralCleanupLayout.Height);
            for(int y=0;y<terrain.height;y++)for(int x=0;x<terrain.width;x++)
                terrain.SetPixel(x,y,map!=null&&map.Layout!=null&&map.Layout.Walk[x,y]?
                    new Color32(182,164,120,255):new Color32(77,88,69,255));
            terrain.Apply(false,false);pools=FindObjectsByType<AcidPool2D>();
        }
        private void BuildArena()
        {
            terrain=NewTexture(48,48);
            for(int y=0;y<48;y++)for(int x=0;x<48;x++)terrain.SetPixel(x,y,
                x==0||x==47||y==0||y==47?new Color32(76,81,70,255):new Color32(178,160,123,255));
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
                var frame=new Rect(Screen.width/scale-232,12,220,210);PixelUITheme.Panel(frame);
                var northHeader=new Rect(frame.x+8,frame.y+5,204,17);
                var inset=new Rect(frame.x+8,frame.y+26,204,160);PixelUITheme.Slot(inset);
                float fit=Mathf.Min((inset.width-8)/world.width,(inset.height-8)/world.height);
                var area=new Rect(inset.center.x-world.width*fit/2,inset.center.y-world.height*fit/2,world.width*fit,world.height*fit);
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
                DrawMarker(area,player.transform.position,10,"You",new Color32(88,234,250,255),round:true);
                if(northStyle==null)northStyle=PixelUITheme.Label(12,true,TextAnchor.MiddleRight);
                GameLocalization.Label(northHeader,"↑ N",northStyle);
                if(tooltipStyle==null)tooltipStyle=PixelUITheme.Label(12,true,TextAnchor.MiddleCenter);
                GameLocalization.Label(new Rect(frame.x+6,frame.yMax-23,frame.width-12,18),hovered??"",tooltipStyle);
                if(Event.current.type==EventType.Repaint)lastDrawnFrame=Time.frameCount;
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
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
