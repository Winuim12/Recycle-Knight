using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace RecycleKnight.Prototype
{
    // Schematic map and existing artwork only; no second scene camera or gameplay state.
    public sealed class MiniMapHUD2D : MonoBehaviour
    {
        private static MiniMapHUD2D instance;
        private Scene scene;
        private PlayerMovement2D player;
        private Rect world;
        private Texture2D terrain;
        private QuestOneArt questArt;
        private CraftingArt craftingArt;
        private MagicalTreeArt treeArt;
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
            questArt=QuestOneArt.Load();craftingArt=CraftingArt.Load();treeArt=MagicalTreeArt.Load();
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
            terrain=NewTexture(128,105);
            var maps=new List<Tilemap>();
            foreach(var map in FindObjectsByType<Tilemap>())
            {
                var renderer=map.GetComponent<TilemapRenderer>();
                if(map.gameObject.scene==scene&&renderer!=null&&renderer.enabled)maps.Add(map);
            }
            maps.Sort((a,b)=>a.GetComponent<TilemapRenderer>().sortingOrder.CompareTo(b.GetComponent<TilemapRenderer>().sortingOrder));
            for(int y=0;y<terrain.height;y++)for(int x=0;x<terrain.width;x++)
            {
                Vector2 point=new Vector2(world.xMin+(x+.5f)*world.width/terrain.width,world.yMin+(y+.5f)*world.height/terrain.height);
                Color color=new Color32(101,145,87,255);
                foreach(var map in maps)
                {
                    if(!map.HasTile(map.WorldToCell(point)))continue;
                    string name=map.name.ToLowerInvariant();
                    if(name.Contains("road"))color=new Color32(89,94,99,255);
                    else if(name.Contains("paving")||name.Contains("pad"))color=new Color32(214,201,169,255);
                    else if(name.Contains("turf"))color=new Color32(64,120,76,255);
                    else if(name.Contains("grass")||name.Contains("lawn"))color=new Color32(101,145,87,255);
                }
                terrain.SetPixel(x,y,color);
            }
            // Use authored physical footprints, preserving connected/U/T-shaped buildings.
            foreach(var building in FindObjectsByType<CampusBuildingVisual>())
            {
                if(building.gameObject.scene!=scene||building.localFootprints==null)continue;
                foreach(var footprint in building.localFootprints)
                {
                    Vector3 a=building.transform.TransformPoint(new Vector3(footprint.xMin,footprint.yMin));
                    Vector3 b=building.transform.TransformPoint(new Vector3(footprint.xMax,footprint.yMax));
                    Paint(Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y)),new Color32(172,182,192,255));
                }
            }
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
        private Rect Marker(Rect area,Vector2 position,float size,string label,Vector2 offset=default)
        {
            Vector2 anchor=MapPoint(area,position),centre=anchor+offset;
            centre.x=Mathf.Clamp(centre.x,area.xMin+size/2,area.xMax-size/2);
            centre.y=Mathf.Clamp(centre.y,area.yMin+size/2,area.yMax-size/2);
            var rect=new Rect(centre.x-size/2,centre.y-size/2,size,size);
            if(rect.Contains(Event.current.mousePosition))hovered=label;
            return rect;
        }
        private static void DrawSprite(Rect area,Sprite sprite)
        {
            if(sprite==null)return;
            var r=sprite.rect;var texture=sprite.texture;
            RecyclingStationArt.Draw(area,texture,new Rect(r.x/texture.width,r.y/texture.height,r.width/texture.width,r.height/texture.height));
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
                var inset=new Rect(frame.x+8,frame.y+8,204,178);PixelUITheme.Slot(inset);
                float fit=Mathf.Min((inset.width-8)/world.width,(inset.height-8)/world.height);
                var area=new Rect(inset.center.x-world.width*fit/2,inset.center.y-world.height*fit/2,world.width*fit,world.height*fit);
                GUI.DrawTexture(area,terrain,ScaleMode.StretchToFill);hovered=null;
                foreach(var pool in pools)
                {
                    if(pool==null||pool.gameObject.scene!=scene)continue;
                    var rect=Marker(area,pool.transform.position,10,"Water");
                    PixelUITheme.Fill(rect,Color.Lerp(new Color(.5f,.65f,.15f),new Color(.2f,.65f,.85f),pool.Progress));
                }
                if(home)DrawHome(area);
                else foreach(var enemy in enemies)
                {
                    if(enemy==null||!enemy.isActiveAndEnabled||enemy.CurrentHealth<=0||enemy.gameObject.scene!=scene)continue;
                    bool boss=enemy.GetComponent<BossEnemy2D>()!=null;
                    var rect=Marker(area,enemy.transform.position,boss?22:14,boss?"Boss":enemy.GetComponent<RangedEnemy2D>()!=null?"Ranged monster":"Melee monster");
                    PixelUITheme.Fill(rect,new Color32(100,30,35,255));HudArt.Draw(rect,HudArt.Icon.Enemy);
                }
                var playerRect=Marker(area,player.transform.position,17,"You");
                PixelUITheme.Fill(new Rect(playerRect.x-1,playerRect.y-1,playerRect.width+2,playerRect.height+2),new Color32(22,36,43,230));
                questArt?.DrawIcon(playerRect,7);
                if(northStyle==null)northStyle=PixelUITheme.Label(12,true,TextAnchor.MiddleRight);
                GUI.Label(new Rect(frame.x+176,frame.y+4,30,17),"N ↑",northStyle);
                if(tooltipStyle==null)tooltipStyle=PixelUITheme.Label(12,true,TextAnchor.MiddleCenter);
                GUI.Label(new Rect(frame.x+6,frame.yMax-23,frame.width-12,18),hovered??"",tooltipStyle);
                if(Event.current.type==EventType.Repaint)lastDrawnFrame=Time.frameCount;
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
        private void DrawHome(Rect area)
        {
            if(recycling!=null)HudArt.Draw(Marker(area,recycling.transform.position,19,"Recycling"),HudArt.Icon.Points);
            if(tree!=null)DrawSprite(Marker(area,tree.transform.position,22,"Magical tree"),treeArt!=null?treeArt.Tree(true):null);
            if(crafting!=null)craftingArt?.DrawComponent(Marker(area,crafting.transform.position,21,"Crafting"),2);
            if(bus!=null)HudArt.Draw(Marker(area,bus.transform.position,17,"Bus stop"),HudArt.Icon.Compass);
            foreach(var guide in guides)
            {
                if(guide==null||guide.gameObject.scene!=scene)continue;
                string name=guide.role==StationGuideNPC2D.GuideRole.Recycling?"An":guide.role==StationGuideNPC2D.GuideRole.Tree?"Bình":"Châu";
                var offset=guide.role==StationGuideNPC2D.GuideRole.Recycling?new Vector2(-12,0):new Vector2(12,8);
                DrawSprite(Marker(area,guide.transform.position,20,name,offset),guide.down);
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
