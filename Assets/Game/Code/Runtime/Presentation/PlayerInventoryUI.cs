using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-900)]
    public sealed class PlayerInventoryUI : MonoBehaviour
    {
        private static PlayerInventoryUI instance;
        private static int consumedFrame=-1;
        private bool open, movementWasEnabled;
        private float previousTimeScale=1;
        private float nextRefresh;
        private PlayerMovement2D player;
        private PrototypeRunState state;
        private List<InventorySlotView> trash, backpack;
        private string selectedKey, selectedKind, feedback;
        private Vector2 trashScroll, backpackScroll;
        private RecyclingStationArt recyclingArt;
        private MagicalTreeArt treeArt;
        private CleanupArt cleanupArt;
        private CraftingArt craftingArt;
        private EquipmentArt equipmentArt;
        public static bool IsOpen => instance!=null&&instance.open;
        public static bool ConsumedInputThisFrame => consumedFrame==Time.frameCount;
        public static void SuppressForFrame() => consumedFrame=Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics(){instance=null;consumedFrame=-1;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap(){if(instance==null)new GameObject("Player Inventory").AddComponent<PlayerInventoryUI>();}
        private void Awake()
        {
            if(instance!=null&&instance!=this){Destroy(gameObject);return;}
            instance=this;DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded+=SceneLoaded;
        }
        private void SceneLoaded(Scene scene,LoadSceneMode mode)
        {
            // GameFlowUI owns the destination scene's time scale.
            open=false;player=null;selectedKey=null;selectedKind=null;consumedFrame=Time.frameCount;
        }
        private void OnDisable(){if(open)Close();}
        private void OnDestroy()
        {
            SceneManager.sceneLoaded-=SceneLoaded;
            if(instance==this){if(open)Close();instance=null;}
        }
        private void Update()
        {
            if(!Application.isFocused)return;
            var keys=Keyboard.current;if(keys==null)return;
            if(open)
            {
                if(player==null||GameFlowUI.IsApplicationMenuOpen){Close();return;}
                if(Time.unscaledTime>=nextRefresh)
                {
                    trash=InventoryViewData.Trash(state,player.GetComponent<CleanupProgress2D>());
                    backpack=InventoryViewData.Backpack(state);nextRefresh=Time.unscaledTime+.25f;
                }
                if(keys.eKey.wasPressedThisFrame||keys.escapeKey.wasPressedThisFrame)Close();
                return;
            }
            if(!keys.eKey.wasPressedThisFrame||ConsumedInputThisFrame||GameFlowUI.IsBlockingGameplay||Time.timeScale<=0)return;
            if(SceneManager.GetActiveScene().name!="HCMUTHome")return;
            if(QuestOneController.HasTalkPriority)return;
            player=SceneReferences.Find<PlayerMovement2D>();
            if(player==null||!player.enabled||player.ActionLocked)return;
            var health=player.GetComponent<PlayerHealth2D>();if(health!=null&&health.IsDefeated)return;
            if(player.GetComponent<PlayerAttack2D>()?.IsAttacking??false)return;
            // Station proximity, not update order, determines who owns E.
            foreach(var station in FindObjectsByType<HomeStation2D>())if(station.HasInteractionPriority)return;
            foreach(var bus in FindObjectsByType<HomeBusStop2D>())if(bus.HasInteractionPriority)return;
            foreach(var tree in FindObjectsByType<MagicalTree2D>())if(tree.HasInteractionPriority)return;
            foreach(var forge in FindObjectsByType<CraftingStation2D>())if(forge.HasInteractionPriority)return;
            foreach(var machine in FindObjectsByType<AutosorterStation2D>())if(machine.HasInteractionPriority)return;
            // Preserve the existing completed-map E return action.
            var visit=player.GetComponent<CleanupProgress2D>();
            if(visit!=null&&visit.IsMapComplete&&player.GetComponent<MapReturn2D>()!=null)return;
            Open();
        }
        private void Open()
        {
            if(player==null||player.gameObject.scene.name!="HCMUTHome"||SceneManager.GetActiveScene().name!="HCMUTHome")return;
            state=PrototypeRunState.GetOrCreate();
            recyclingArt=RecyclingStationArt.Load();treeArt=MagicalTreeArt.Load();cleanupArt=CleanupArt.Load();
            craftingArt=CraftingArt.Load();
            equipmentArt=EquipmentArt.Load();
            trash=InventoryViewData.Trash(state,player.GetComponent<CleanupProgress2D>());
            backpack=InventoryViewData.Backpack(state);
            nextRefresh=Time.unscaledTime+.25f;
            trashScroll=backpackScroll=Vector2.zero;selectedKey=selectedKind=null;
            feedback="Select equipment, then its matching slot.";
            previousTimeScale=Time.timeScale;movementWasEnabled=player.enabled;
            player.enabled=false;open=true;Time.timeScale=0;SuppressForFrame();GameFeedback.Play("open");
        }
        private void Close()
        {
            if(!open)return;
            open=false;SuppressForFrame();
            if(!GameFlowUI.IsApplicationMenuOpen)Time.timeScale=previousTimeScale;
            if(player!=null&&movementWasEnabled)
            {
                var health=player.GetComponent<PlayerHealth2D>();if(health==null||!health.IsDefeated)player.enabled=true;
            }
            selectedKey=selectedKind=null;
        }
        private void Select(InventorySlotView item)
        {
            selectedKey=item.key;selectedKind=item.kind;
            feedback=item.name+" ("+item.count+")";
            if(item.kind=="weapon"||item.kind=="armor")feedback+=" — click its matching equipment slot.";
            if(item.icon=="fertilizer")feedback="Stand near the cleaned magical tree and right-click to use fertilizer.";
        }
        private void UseSelected()
        {
            if(selectedKey=="diamond-apple")
            {
                if(state.TryConsumeDiamondApple())
                {player.GetComponent<PlayerHealth2D>()?.RefreshPermanentHealthBonus();feedback="Maximum health permanently increased by 5.";backpack=InventoryViewData.Backpack(state);}
                else feedback="No diamond apple available, or maximum bonus reached.";
                return;
            }
            if(selectedKey=="golden-apple")
            {
                if(state.TryConsumeGoldenApple())
                {player.GetComponent<PlayerHealth2D>()?.RefreshPermanentHealthBonus();feedback="Maximum health permanently increased by 1.";backpack=InventoryViewData.Backpack(state);}
                else feedback="No golden apple available, or maximum bonus reached.";
                return;
            }
        }
        private void Equipment(Rect rect,string kind)
        {
            PixelUITheme.Slot(rect);
            var equipped=state.Inventory.Equipped(kind);
            if(equipped!=null)DrawIcon(new Rect(rect.x+5,rect.y+5,rect.width-10,rect.height-24),
                new InventorySlotView{name=equipped.name,icon=equipped.id,kind=kind});
            else
            {
                var color=GUI.color;GUI.color=new Color(.7f,.7f,.7f,.6f);
                HudArt.Draw(new Rect(rect.center.x-27,rect.y+13,54,54),kind=="weapon"?HudArt.Icon.Attack:HudArt.Icon.EmptyShield);GUI.color=color;
            }
            GameLocalization.Label(new Rect(rect.x,rect.yMax-24,rect.width,22),kind.ToUpperInvariant(),PixelUITheme.Label(15,true,TextAnchor.MiddleCenter));
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none))
            {
                if(selectedKey!=null&&(selectedKind=="weapon"||selectedKind=="armor"))
                {
                    if(selectedKind!=kind){feedback="Choose the matching equipment slot.";return;}
                    feedback=state.TryEquipItem(selectedKey,kind)?"Equipment selected.":"That item is no longer available.";
                    selectedKey=selectedKind=null;
                }
                else if(equipped!=null){state.UnequipItem(kind);feedback="Equipment returned to backpack.";}
                else feedback="Select a matching item from your backpack first.";
            }
            if(rect.Contains(Event.current.mousePosition)&&equipped!=null)hover=equipped.name+" — click to unequip";
        }
        private string hover;
        private void OnGUI()
        {
            if(!open||state==null||player==null||GameFlowUI.IsApplicationMenuOpen)return;
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            float scale=Mathf.Max(.01f,Mathf.Min(Screen.width/1280f,Screen.height/800f));
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));GUI.depth=-80;GUI.color=Color.white;
            try
            {
                var panel=new Rect((Screen.width/scale-1240)/2,(Screen.height/scale-780)/2,1240,780);
                PixelUITheme.Fill(new Rect(0,0,Screen.width/scale,Screen.height/scale),new Color(0,0,0,.8f));
                PixelUITheme.Panel(panel);
                GameLocalization.Label(new Rect(panel.x+18,panel.y+9,900,40),"INVENTORY",PixelUITheme.Label(30,true));
                if(PixelUITheme.Button(new Rect(panel.xMax-94,panel.y+12,76,32),"Close"))Close();
                hover=null;
                var left=new Rect(panel.x+12,panel.y+60,286,674);PixelUITheme.Panel(left);
                var preview=new Rect(left.x+12,left.y+12,262,310);PixelUITheme.Slot(preview);
                PixelUITheme.Fill(new Rect(preview.x+5,preview.y+5,preview.width-10,preview.height-10),new Color32(63,65,67,255));
                var modelArea=new Rect(preview.x+20,preview.y+15,preview.width-40,preview.height-30);
                StudentCharacterPreview.Draw(modelArea,state.FemalePlayer,true);
                var health=player.GetComponent<PlayerHealth2D>();
                int max=health!=null?health.MaximumHealth:5+state.MaximumHealthBonus;
                string hp=health!=null?health.CurrentHealth+" / "+max:max+" / "+max+" (home)";
                Stat(new Rect(left.x+12,left.y+332,262,34),"HP",hp);
                Stat(new Rect(left.x+12,left.y+370,262,34),"DAMAGE",(state.EquippedWeaponDamage>0?state.EquippedWeaponDamage:state.BaseAttackDamage+state.AttackDamageBonus).ToString());
                Stat(new Rect(left.x+12,left.y+408,262,34),"ARMOR",state.EquippedArmorRemaining+" / "+state.EquippedArmorCapacity);
                Equipment(new Rect(left.x+14,left.y+456,122,108),"weapon");
                Equipment(new Rect(left.x+150,left.y+456,122,108),"armor");
                GameLocalization.Label(new Rect(left.x+12,left.y+578,262,40),"Recycling points: "+state.CleanupPoints,PixelUITheme.Label(17));
                if(selectedKey=="golden-apple"||selectedKey=="diamond-apple")
                {if(PixelUITheme.Button(new Rect(left.x+12,left.y+622,262,36),selectedKey=="diamond-apple"?"Eat diamond apple":"Eat golden apple",18)){UseSelected();if(!open)return;}}
                else GameLocalization.Label(new Rect(left.x+12,left.y+622,262,40),"Click equipped item to unequip.",PixelUITheme.Label(15));
                DrawBag(new Rect(panel.x+310,panel.y+60,918,330),"TRASH BAG",trash,ref trashScroll);
                DrawBag(new Rect(panel.x+310,panel.y+404,918,330),"BACKPACK",backpack,ref backpackScroll);
                GameLocalization.Label(new Rect(panel.x+18,panel.yMax-38,1000,28),hover??feedback,PixelUITheme.Label(16));
                GameLocalization.Label(new Rect(panel.xMax-164,panel.yMax-38,145,28),"E / Esc: Close",PixelUITheme.Label(16,true));
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
        private static void Stat(Rect rect,string label,string value)
        {
            PixelUITheme.Slot(rect);
            HudArt.Draw(new Rect(rect.x+6,rect.y+4,26,26),label=="HP"?HudArt.Icon.Heart:label=="DAMAGE"?HudArt.Icon.Attack:HudArt.Icon.Shield);
            GameLocalization.Label(new Rect(rect.x+38,rect.y+4,105,28),label,PixelUITheme.Label(15,true));
            GameLocalization.Label(new Rect(rect.x+143,rect.y+4,rect.width-149,28),value,PixelUITheme.Label(Mathf.Clamp(185/Mathf.Max(1,value.Length),10,18),true,TextAnchor.UpperRight));
        }
        private void DrawBag(Rect panel,string title,List<InventorySlotView> items,ref Vector2 scroll)
        {
            PixelUITheme.Panel(panel);GameLocalization.Label(new Rect(panel.x+12,panel.y+7,panel.width-24,28),title,PixelUITheme.Label(23,true));
            float cell=(panel.width-42)/10;float viewportHeight=cell*3;
            var viewport=new Rect(panel.x+10,panel.y+44,panel.width-20,viewportHeight);
            int rows=Mathf.Max(3,Mathf.CeilToInt(items.Count/10f));
            scroll.y=Mathf.Clamp(scroll.y,0,Mathf.Max(0,(rows-3)*cell));scroll.x=0;
            var originalThumb=GUI.skin.verticalScrollbarThumb;
            GUI.skin.verticalScrollbarThumb=PixelUITheme.ScrollThumb;
            scroll=GUI.BeginScrollView(viewport,scroll,new Rect(0,0,cell*10,rows*cell),false,true,GUIStyle.none,PixelUITheme.ScrollTrack);
            try
            {
                int start=Mathf.Max(0,Mathf.FloorToInt(scroll.y/cell)),end=Mathf.Min(rows,start+4);
                for(int row=start;row<end;row++)for(int col=0;col<10;col++)
                {
                    int index=row*10+col;var rect=new Rect(col*cell,row*cell,cell-4,cell-4);
                    PixelUITheme.Slot(rect);if(index>=items.Count)continue;
                    var item=items[index];
                    if(item.key==selectedKey)PixelUITheme.Fill(new Rect(rect.x+3,rect.y+3,rect.width-6,rect.height-6),new Color32(195,209,177,255));
                    DrawIcon(new Rect(rect.x+7,rect.y+5,rect.width-14,rect.height-12),item);
                    var countRect=new Rect(rect.xMax-43,rect.yMax-24,40,21);
                    PixelUITheme.Fill(countRect,PixelUITheme.PanelColor);GameLocalization.Label(countRect,item.count.ToString(),PixelUITheme.Label(16,true,TextAnchor.MiddleRight));
                    if(state.Inventory.WeaponKey==item.key||state.Inventory.ArmorKey==item.key)
                        GameLocalization.Label(new Rect(rect.x+4,rect.y+3,70,20),"Equipped",PixelUITheme.Label(11,true));
                    if(rect.Contains(Event.current.mousePosition))hover=item.name+" × "+item.count;
                    if(GUI.Button(rect,GUIContent.none,GUIStyle.none))Select(item);
                }
            }
            finally{GUI.EndScrollView();GUI.skin.verticalScrollbarThumb=originalThumb;}
        }
        private void DrawIcon(Rect rect,InventorySlotView item)
        {
            if(item.icon=="diamond-apple")
            {var diamond=DiamondTreeArt.Load();if(diamond!=null){diamond.DrawApple(rect);return;}}
            if(equipmentArt!=null&&(EquipmentRules.Damage(item.icon)>0||EquipmentRules.Armor(item.icon)>0))
            {equipmentArt.DrawIcon(rect,item.icon);return;}
            int materialIndex=CraftingRecipes.MaterialIndex(item.icon);
            if(materialIndex>=0&&craftingArt!=null){craftingArt.DrawMaterial(rect,materialIndex);return;}
            if(item.trash&&recyclingArt!=null&&recyclingArt.trash!=null)
            {RecyclingStationArt.Draw(rect,recyclingArt.trash,recyclingArt.TrashUV(item.category,item.name));return;}
            if((item.icon=="fertilizer"||item.icon=="golden-apple")&&treeArt!=null)
            {treeArt.DrawItem(rect,item.icon=="golden-apple");return;}
            if(item.icon=="legacy-material"){HudArt.Draw(rect,HudArt.Icon.Material);return;}
            if(item.icon=="legacy-treatment"){HudArt.Draw(rect,HudArt.Icon.Treatment);return;}
            // Future crafting/material icons are not fabricated from the review screenshot.
            string caption=item.name??item.icon??"Item";
            GameLocalization.Label(rect,caption,PixelUITheme.Label(13,true,TextAnchor.MiddleCenter));
        }
        private static void DrawSprite(Rect rect,Sprite sprite)
        {
            if(sprite==null)return;
            var r=sprite.textureRect;var texture=sprite.texture;
            RecyclingStationArt.Draw(rect,texture,new Rect(r.x/texture.width,r.y/texture.height,r.width/texture.width,r.height/texture.height));
        }
        private void DrawArmorPreview(Rect area,Sprite body)
        {
            string id=state.Inventory.Equipped("armor")?.id;if(body==null||id==null||equipmentArt==null)return;
            var pose=EquipmentPose2D.Measure(body);float pixelScale=Mathf.Min(area.width/body.rect.width,area.height/body.rect.height);
            float unit=pixelScale*body.pixelsPerUnit;
            var origin=new Vector2(area.center.x-body.rect.width*pixelScale*.5f+body.pivot.x*pixelScale,
                area.center.y+body.rect.height*pixelScale*.5f-body.pivot.y*pixelScale);
            for(int i=0;i<2;i++)
            {
                var part=equipmentArt.Armor(id,StudentFacing.Down,i==1);var size=i==1?pose.headSize:pose.chestSize*.98f;
                var centre=i==1?pose.head:pose.chest;
                float scale=Mathf.Min(size.x/part.bounds.size.x,size.y/part.bounds.size.y);
                var rendered=part.bounds.size*scale*unit;
                DrawSprite(new Rect(origin.x+centre.x*unit-rendered.x*.5f,origin.y-centre.y*unit-rendered.y*.5f,rendered.x,rendered.y),part);
            }
        }
    }
}
