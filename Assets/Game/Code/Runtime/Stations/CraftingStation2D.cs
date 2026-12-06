using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-850), DisallowMultipleComponent]
    public sealed class CraftingStation2D : MonoBehaviour
    {
        [Min(.5f)] public float interactionRadius=1.8f;
        [Min(1)] public int strikesRequired=10;
        [Min(.01f)] public float strikeInterval=.1f;
        [Tooltip("Fraction of the forging gauge lost per real second between hammer hits.")]
        [Min(0)] public float forgingDecayPerSecond=.12f;
        private static CraftingStation2D active;
        public static bool AnyOpen=>active!=null&&active.open;
        public bool IsOpen=>open;
        private PlayerMovement2D player;
        private PrototypeRunState state;
        private CraftingStationVisual2D visual;
        private CraftingArt art;
        private EquipmentArt equipmentArt;
        private bool open,movementWasEnabled,cursorWasVisible,hammerCursor;
        private float previousTimeScale,nextStrike,hitUntil;
        private Vector2 hitPoint,recipeScroll;
        private readonly int[] placed=new int[4];
        private int selected,held=-1;
        private float forgingProgress;
        private string message="Choose a recipe. Drag materials onto the table.";
        private CraftingRecipe Recipe=>CraftingRecipes.Forge[Mathf.Clamp(selected,0,CraftingRecipes.Forge.Length-1)];
        public Vector2 InteractionPoint
        {
            get
            {
                var v=visual!=null?visual:GetComponent<CraftingStationVisual2D>();
                if(v!=null&&v.tableFootprint!=null)
                {
                    var c=v.tableFootprint;
                    return c.transform.TransformPoint(c.offset-new Vector2(0,c.size.y*.5f));
                }
                return transform.position;
            }
        }
        public bool HasInteractionPriority
        {
            get
            {
                var p=player!=null?player:SceneReferences.Find<PlayerMovement2D>();
                return isActiveAndEnabled&&(open||(p!=null&&Vector2.Distance(p.transform.position,InteractionPoint)<=interactionRadius));
            }
        }
        private float Scale=>Mathf.Max(.01f,Mathf.Min(Screen.width/1280f,Screen.height/800f));
        private Rect Panel=>new Rect((Screen.width/Scale-1240)/2,(Screen.height/Scale-780)/2,1240,780);
        private Rect Table=>new Rect(Panel.x+520,Panel.y+270,660,188);
        private Rect Bag=>new Rect(Panel.x+535,Panel.y+465,650,250);
        private Vector2 MousePoint
        {
            get{var p=Mouse.current?.position.ReadValue()??Vector2.zero;return new Vector2(p.x/Scale,(Screen.height-p.y)/Scale);}
        }
        private Rect MaterialRect(int i)=>new Rect(Bag.x+74+i*125,Bag.y+75+(i%2)*8,82,82);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>active=null;
        private void Awake()
        {visual=GetComponent<CraftingStationVisual2D>();state=PrototypeRunState.GetOrCreate();art=CraftingArt.Load();equipmentArt=EquipmentArt.Load();}
        private void Update()
        {
            if(!Application.isFocused){held=-1;SetHammerCursor(false);return;}
            if(player==null)player=SceneReferences.Find<PlayerMovement2D>();
            var keys=Keyboard.current;
            if(open)
            {
                if(QuestFiveHome2D.IsTeachingWorkbench){SetHammerCursor(false);Cursor.visible=true;return;}
                if(player==null||GameFlowUI.IsApplicationMenuOpen){Close();return;}
                if(PlayerInventoryUI.ConsumedInputThisFrame)return;
                if((keys?.eKey.wasPressedThisFrame??false)||(keys?.escapeKey.wasPressedThisFrame??false)){Close();return;}
                if(forgingProgress>0)
                    forgingProgress=Mathf.Max(0,forgingProgress-Mathf.Max(0,forgingDecayPerSecond)*Time.unscaledDeltaTime);
                HandleMouse();return;
            }
            if(player==null||!HasInteractionPriority||GameFlowUI.IsBlockingGameplay||Time.timeScale<=0||
                PlayerInventoryUI.ConsumedInputThisFrame||!(keys?.eKey.wasPressedThisFrame??false))return;
            if(QuestFiveHome2D.HasTalkPriority||QuestSixHome2D.HasTalkPriority)return;
            Open();
        }
        private void Open()
        {
            if(!QuestOneController.CanUse("crafting")){GameFeedback.Notify("Châu will introduce crafting in a later guide quest.");return;}
            if(open||!player.enabled||player.ActionLocked||AnyOpen||GameFlowUI.IsBlockingGameplay)return;
            var health=player.GetComponent<PlayerHealth2D>();if(health!=null&&health.IsDefeated)return;
            if(player.GetComponent<PlayerAttack2D>()?.IsAttacking??false)return;
            if((SceneReferences.Find<HomeStation2D>()?.IsOpen??false)||(SceneReferences.Find<HomeBusStop2D>()?.IsMenuOpen??false)||
                (SceneReferences.Find<MagicalTree2D>()?.IsOpen??false))return;
            Clear();open=true;active=this;movementWasEnabled=player.enabled;previousTimeScale=Time.timeScale;
            cursorWasVisible=Cursor.visible;player.enabled=false;Time.timeScale=0;PlayerInventoryUI.SuppressForFrame();GameFeedback.Play("forge-open");
        }
        private void Close()
        {
            if(!open)return;
            Clear();open=false;if(active==this)active=null;SetHammerCursor(false);Cursor.visible=cursorWasVisible;
            if(!GameFlowUI.IsApplicationMenuOpen)Time.timeScale=previousTimeScale;
            if(player!=null&&movementWasEnabled)
            {var health=player.GetComponent<PlayerHealth2D>();if(health==null||!health.IsDefeated)player.enabled=true;}
            PlayerInventoryUI.SuppressForFrame();
        }
        public void CloseForGuide()=>Close();
        private void OnDisable()=>Close();
        private void OnDestroy()=>Close();
        private void Clear()
        {for(int i=0;i<4;i++)placed[i]=0;held=-1;forgingProgress=0;nextStrike=0;hitUntil=0;}
        private int Stock(int i)=>state.Inventory.Quantity(CraftingRecipes.MaterialIds[i],"material");
        private bool Ready()
        {
            if(!state.KnowsRecipe(Recipe.id)||Recipe.kind=="machine")return false;
            for(int i=0;i<4;i++)if(placed[i]!=Recipe.cost[i]||Stock(i)<placed[i])return false;
            return true;
        }
        private void HandleMouse()
        {
            var mouse=Mouse.current;if(mouse==null){SetHammerCursor(false);return;}
            var point=MousePoint;
            SetHammerCursor(held<0&&Table.Contains(point));
            if(mouse.leftButton.wasPressedThisFrame)
            {
                for(int i=0;i<4;i++)if(MaterialRect(i).Contains(point)&&Stock(i)>placed[i]){held=i;SetHammerCursor(false);return;}
                if(Table.Contains(point))Strike(point);
            }
            if(held>=0&&mouse.leftButton.wasReleasedThisFrame)
            {
                int item=held;held=-1;
                if(!Table.Contains(point))return;
                if(!state.KnowsRecipe(Recipe.id)){message="Learn this recipe first ("+Recipe.knowledgeCost+" recycling points).";return;}
                if(Recipe.kind=="machine"){message="Machine installation is a separate pending task.";return;}
                if(Stock(item)<=placed[item]||placed[item]>=Recipe.cost[item])
                {message="That material is not needed, or the recipe already has enough.";return;}
                placed[item]++;forgingProgress=0;
                message=Ready()?"Ingredients ready. Click the table to hammer until green.":"Add the remaining recipe materials.";
                GameFeedback.Play("forge-place");
            }
        }
        private int strikeSound;
        private void Strike(Vector2 point)
        {
            if(!Ready()){message="Place all required materials before hammering.";return;}
            if(Time.unscaledTime<nextStrike)return;
            nextStrike=Time.unscaledTime+Mathf.Max(.01f,strikeInterval);
            forgingProgress=Mathf.Min(1,forgingProgress+1f/Mathf.Max(1,strikesRequired));
            hitPoint=point;hitUntil=Time.unscaledTime+.15f;GameFeedback.Play("forge-hit-"+(strikeSound++%3));
            if(forgingProgress<1)return;
            if(state.TryForgeRecipe(Recipe.id))
            {
                for(int i=0;i<4;i++)placed[i]=0;
                forgingProgress=0;
                message=Recipe.name+" forged! Equip it from your backpack.";
                GameFeedback.Play("forge-done");
            }
            else{Clear();message="Stock changed or backpack limit reached. No materials consumed.";}
        }
        private void SetHammerCursor(bool value)
        {
            if(value==hammerCursor)return;hammerCursor=value;
            Cursor.visible=value?false:cursorWasVisible;
        }
        private void OnGUI()
        {
            if(!open)
            {
                if(QuestFiveHome2D.HasTalkPriority||QuestSixHome2D.HasTalkPriority)return;
                if(!HasInteractionPriority||GameFlowUI.IsBlockingGameplay)return;
                var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
                var hint=new Rect((Screen.width/Scale-440)/2,Screen.height/Scale-78,440,42);
                PixelUITheme.Panel(hint);GameLocalization.Label(hint,"CRAFTING STATION  |  Press E",PixelUITheme.Label(21,true,TextAnchor.MiddleCenter));
                GUI.matrix=old;return;
            }
            if(state==null||(GameFlowUI.IsApplicationMenuOpen&&!QuestFiveHome2D.IsTeachingWorkbench))return;
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));GUI.color=Color.white;GUI.depth=-80;
            bool enabled=GUI.enabled;
            try{if(QuestFiveHome2D.IsTeachingWorkbench)GUI.enabled=false;Draw();}
            finally{GUI.enabled=enabled;GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
        private void Draw()
        {
            var p=Panel;PixelUITheme.Fill(new Rect(0,0,Screen.width/Scale,Screen.height/Scale),new Color(0,0,0,.8f));PixelUITheme.Panel(p);
            GameLocalization.Label(new Rect(p.x+18,p.y+10,1000,38),"CRAFTING STATION",PixelUITheme.Label(29,true));
            if(PixelUITheme.Button(new Rect(p.xMax-100,p.y+12,82,32),"Close"))Close();
            GameLocalization.Label(new Rect(p.x+18,p.y+51,1100,25),"Drag materials onto the table. Keep hammering to beat the falling bar and reach green.",PixelUITheme.Label(18));
            DrawRecipes(new Rect(p.x+14,p.y+86,332,640));
            var artRect=new Rect(p.x+474,p.y+92,744,416);art?.DrawComponent(artRect,0);
            var gauge=new Rect(p.x+382,p.y+144,38,450);DrawGauge(gauge);
            PixelUITheme.FitLabel(new Rect(p.x+352,p.y+102,116,28),"FORGING",18,true,TextAnchor.MiddleCenter);
            PixelUITheme.FitLabel(new Rect(p.x+426,p.y+150,72,24),"READY",14,true,TextAnchor.MiddleLeft,10);
            for(int i=0;i<4;i++)if(placed[i]>0)
            {
                var r=new Rect(Table.x+55+i*140,Table.y+62,84,80);art?.DrawMaterial(r,i);
                var label=new Rect(r.x,r.yMax-4,r.width,23);PixelUITheme.Fill(label,PixelUITheme.PanelColor);
                GameLocalization.Label(label,placed[i]+" / "+Recipe.cost[i],PixelUITheme.Label(16,true,TextAnchor.MiddleCenter));
            }
            art?.DrawComponent(new Rect(Bag.x-20,Bag.y-15,Bag.width+40,Bag.height+32),1);
            for(int i=0;i<4;i++)
            {
                int count=Mathf.Max(0,Stock(i)-placed[i]);var r=MaterialRect(i);
                if(count>0)art?.DrawMaterial(r,i);
                var label=new Rect(r.x-5,r.yMax+3,r.width+10,25);PixelUITheme.Panel(label);
                GameLocalization.Label(label,count.ToString(),PixelUITheme.Label(16,true,TextAnchor.MiddleCenter));
            }
            if(PixelUITheme.Button(new Rect(p.x+370,p.y+652,110,48),"Clear table",16))
            {Clear();message="Table cleared. Reserved materials are available again.";}
            GameLocalization.Label(new Rect(p.x+18,p.yMax-36,1050,28),message,PixelUITheme.Label(16));
            GameLocalization.Label(new Rect(p.xMax-152,p.yMax-36,140,28),"E / Esc: Close",PixelUITheme.Label(16,true));
            if(Time.unscaledTime<hitUntil)art?.DrawComponent(new Rect(hitPoint.x-38,hitPoint.y-38,76,76),3);
            if(held>=0)art?.DrawMaterial(new Rect(MousePoint.x-36,MousePoint.y-36,72,72),held);
            else if(hammerCursor)
            {
                var old=GUI.matrix;
                if(Time.unscaledTime<hitUntil)GUIUtility.RotateAroundPivot(-22,MousePoint*Scale); // pivot is in screen pixels
                art?.DrawComponent(new Rect(MousePoint.x-20,MousePoint.y-32,86,86),2);GUI.matrix=old;
            }
        }
        private void DrawGauge(Rect rect)
        {
            PixelUITheme.Slot(rect);var inner=new Rect(rect.x+5,rect.y+5,rect.width-10,rect.height-10);
            PixelUITheme.Fill(inner,new Color32(177,45,40,255));
            PixelUITheme.Fill(new Rect(inner.x,inner.y,inner.width,inner.height*.08f),new Color32(60,175,58,255));
            float value=Mathf.Clamp01(forgingProgress);
            float y=Mathf.Lerp(inner.yMax-3,inner.y+3,value);
            PixelUITheme.Fill(new Rect(rect.x-7,y-3,rect.width+14,6),PixelUITheme.Ink);
            GameLocalization.Label(new Rect(rect.x-12,rect.yMax+8,68,30),Mathf.RoundToInt(value*100)+"%",PixelUITheme.Label(17,true,TextAnchor.MiddleCenter));
        }
        private void DrawRecipes(Rect panel)
        {
            PixelUITheme.Panel(panel);
            GameLocalization.Label(new Rect(panel.x+12,panel.y+10,panel.width-24,30),"RECIPES",PixelUITheme.Label(22,true));
            GameLocalization.Label(new Rect(panel.x+12,panel.y+44,panel.width-24,25),"Recycling points: "+state.CleanupPoints,PixelUITheme.Label(18));
            var area=new Rect(panel.x+10,panel.y+80,panel.width-20,350);
            recipeScroll=GUI.BeginScrollView(area,recipeScroll,new Rect(0,0,area.width-20,CraftingRecipes.Forge.Length*43));
            try
            {
                for(int i=0;i<CraftingRecipes.Forge.Length;i++)
                {
                    var r=CraftingRecipes.Forge[i];
                    if(PixelUITheme.Button(new Rect(0,i*43,area.width-24,39),r.name+(state.KnowsRecipe(r.id)?"":" [locked]"),16,selected==i)&&selected!=i)
                    {selected=i;Clear();message="Recipe selected: "+r.name;}
                }
            }
            finally{GUI.EndScrollView();}
            GameLocalization.Label(new Rect(panel.x+12,panel.y+444,panel.width-24,34),Recipe.name,PixelUITheme.Label(21,true));
            equipmentArt?.DrawIcon(new Rect(panel.x+12,panel.y+486,76,76),Recipe.id);
            DrawRecipeCosts(new Rect(panel.x+100,panel.y+490,panel.width-112,28));
            string stat=Recipe.kind=="weapon"?"Damage: "+EquipmentRules.Damage(Recipe.id):"Armor points: "+EquipmentRules.Armor(Recipe.id);
            GameLocalization.Label(new Rect(panel.x+100,panel.y+527,panel.width-112,30),stat,PixelUITheme.Label(18,true));
            if(!state.KnowsRecipe(Recipe.id))
            {
                bool enabled=GUI.enabled;GUI.enabled=state.CleanupPoints>=Recipe.knowledgeCost;
                if(PixelUITheme.Button(new Rect(panel.x+12,panel.y+580,panel.width-24,48),"Learn recipe — "+Recipe.knowledgeCost+" points",17))
                    message=state.TryLearnRecipe(Recipe.id)?"Recipe learned. Place the required materials.":"Not enough points.";
                GUI.enabled=enabled;
            }
            else GameLocalization.Label(new Rect(panel.x+12,panel.y+580,panel.width-24,48),"Recipe learned. Add ingredients and hammer the table.",PixelUITheme.Label(17));
        }
        private void DrawRecipeCosts(Rect row)
        {
            var style=PixelUITheme.Label(17,true,TextAnchor.MiddleLeft);
            style.wordWrap=false;style.padding=new RectOffset(0,0,0,0);
            // Measure the complete number, rather than squeezing it into a one-digit slot.
            // Fit the entire row when recipes contain four ingredients or larger quantities.
            for(int size=17;size>=12;size--)
            {
                style.fontSize=size;float required=0;int count=0;
                for(int i=0;i<4;i++)if(Recipe.cost[i]>0)
                {
                    if(count++>0)required+=style.CalcSize(new GUIContent(":")).x+6;
                    required+=Mathf.Ceil(style.CalcSize(new GUIContent(Recipe.cost[i].ToString())).x)+4+22+4;
                }
                if(required<=row.width)break;
            }
            float x=row.x;int drawn=0;
            for(int i=0;i<4;i++)if(Recipe.cost[i]>0)
            {
                if(drawn++>0)
                {
                    float separator=style.CalcSize(new GUIContent(":")).x+6;
                    GameLocalization.Label(new Rect(x,row.y,separator,row.height),":",style);x+=separator;
                }
                string quantity=Recipe.cost[i].ToString();
                float width=Mathf.Ceil(style.CalcSize(new GUIContent(quantity)).x)+4;
                GameLocalization.Label(new Rect(x,row.y,width,row.height),quantity,style);x+=width;
                art?.DrawMaterial(new Rect(x,row.y+2,22,row.height-4),i);x+=26;
            }
        }
    }
}
