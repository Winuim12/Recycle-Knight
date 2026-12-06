using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecycleKnight.Prototype
{
    public sealed class HomeStation2D : MonoBehaviour
    {
        private static readonly WasteCategory[] Bins = { WasteCategory.Other, WasteCategory.Recyclable, WasteCategory.Organic, WasteCategory.Hazardous };
        private static readonly string[] BinNames = { "OTHER WASTE", "RECYCLABLE", "ORGANIC / FOOD", "HAZARDOUS" };
        private sealed class BagEntry
        {
            public int InventoryIndex;
            public CleanupProgress2D.CollectedWaste Item;
        }
        [SerializeField, Min(0.5f)] private float interactionRadius = 2f;
        private PlayerMovement2D player;
        private PrototypeRunState runState;
        private RecyclingStationArt art;
        private CraftingArt materialArt;
        private MagicalTreeArt treeArt;
        private float nextRewardSettlement;
        private SpriteRenderer worldBins;
        private bool open, movementWasEnabled;
        private int flashingBin = -1;
        private bool lastSortCorrect;
        private float binFlashUntil;
        private int lastAutoSortFrame=-1;
        private string feedback;
        private readonly RecyclingBagLayout layout = new RecyclingBagLayout();
        private readonly List<BagEntry> visible = new List<BagEntry>();
        public bool IsOpen => open;
        public bool OpenForGuide(){if(!open)Open();return open;}
        public void CloseForGuide(){Close();PlayerInventoryUI.SuppressForFrame();}
        public bool HasInteractionPriority => isActiveAndEnabled && (open || IsNearby);

        private void Awake()
        {
            player = SceneReferences.Find<PlayerMovement2D>(); runState = PrototypeRunState.GetOrCreate();
            art = RecyclingStationArt.Load(); materialArt=CraftingArt.Load();treeArt=MagicalTreeArt.Load();ResolveWorldBins();
        }
        private void ResolveWorldBins()
        {
            float nearest = float.PositiveInfinity;
            foreach (var prop in FindObjectsByType<CampusProp2D>())
            {
                if (prop.kind != "bins" || prop.gameObject.scene != gameObject.scene) continue;
                float distance = (prop.transform.position - transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                var renderer = prop.GetComponent<SpriteRenderer>();
                if (renderer != null) { nearest = distance; worldBins = renderer; }
            }
        }
        private void OnDisable() => Close();
        private void OnApplicationFocus(bool focused) { if (!focused) layout.Release(); }
        private bool IsNearby => player != null && Vector2.Distance(player.transform.position, transform.position) <= interactionRadius&&
            !(SceneReferences.Find<AutosorterStation2D>()?.HasInteractionPriority??false);
        private float Scale => Mathf.Max(0.01f, Mathf.Min(Screen.width / 1280f, Screen.height / 800f));
        private Rect Panel => new Rect((Screen.width / Scale - 1240f) * .5f, (Screen.height / Scale - 780f) * .5f, 1240, 780);
        private Rect BinRect(int index) => new Rect(Panel.x + 32 + index * 294, Panel.y + 174, 282, 210);
        private Rect BinImageRect(int index) => new Rect(Panel.x + 32 + index * 294, Panel.y + 70, 282, 304);
        private Rect BagRect => new Rect(Panel.x + 80, Panel.y + 470, 1080, 270);
        private Vector2 BagOrigin => new Vector2(Panel.x + 340, Panel.y + 535);
        private Vector2 MousePosition
        {
            get { var p = Mouse.current.position.ReadValue(); return new Vector2(p.x / Scale, (Screen.height - p.y) / Scale); }
        }
        private void Update()
        {
            if (!Application.isFocused) { layout.Release(); return; }
            if (player == null) player = SceneReferences.Find<PlayerMovement2D>();
            if (player == null) return;
            if (GameFlowUI.IsBlockingGameplay) { layout.Release(); return; }
            if (open)
            {
                if ((Keyboard.current?.eKey.wasPressedThisFrame ?? false) || (Keyboard.current?.escapeKey.wasPressedThisFrame ?? false)) { Close(); return; }
                SynchronizeItems(); UpdateDrag();
                if(Time.unscaledTime>=nextRewardSettlement)
                {
                    int paid=runState.SettlePendingRecyclingOutputs();nextRewardSettlement=Time.unscaledTime+.25f;
                    if(paid>0)feedback="Queued recycling rewards delivered. Latest: +"+runState.LastRecyclingOutput+".";
                }
            }
            else if (IsNearby && (Keyboard.current?.eKey.wasPressedThisFrame ?? false)) Open();
        }
        private void Open()
        {
            if(QuestEightHome2D.HasTalkPriority)return;
            var guidance=runState.Guidance;
            if(guidance.Enabled&&guidance.map1Runs==0){GameFeedback.Notify("Finish your first Map 1 run to unlock recycling.");return;}
            if (open || player == null) return;
            var health = player.GetComponent<PlayerHealth2D>(); if (health != null && health.IsDefeated) return;
            movementWasEnabled = player.enabled; player.enabled = false;
            open = true; visible.Clear(); layout.Clear(); SynchronizeItems(); GameFeedback.Play("recycle-open");
            int paid=runState.SettlePendingRecyclingOutputs();nextRewardSettlement=Time.unscaledTime+.25f;
            if(paid>0)feedback="Saved recycling rewards delivered. Latest: +"+runState.LastRecyclingOutput+".";
        }
        private void Close()
        {
            bool wasOpen = open; open = false; layout.Release();
            if (wasOpen && player != null && movementWasEnabled)
            {
                var health = player.GetComponent<PlayerHealth2D>(); if (health == null || !health.IsDefeated) player.enabled = true;
            }
        }
        private static bool SameItem(CleanupProgress2D.CollectedWaste a, CleanupProgress2D.CollectedWaste b)
            => a.ItemId == b.ItemId && a.DisplayName == b.DisplayName && a.Category == b.Category &&
                a.SpriteVariant == b.SpriteVariant;
        private void SynchronizeItems()
        {
            // Debug inventory restore or another bag mutation can replace the list while the menu is open.
            foreach (var entry in visible)
                if (entry.InventoryIndex >= runState.UnsortedCount || !SameItem(entry.Item, runState.UnsortedItems[entry.InventoryIndex]))
                { visible.Clear(); layout.Clear(); break; }
            if (layout.Held >= 0) return;
            for (int index = 0; index < runState.UnsortedCount && visible.Count < RecyclingBagLayout.Capacity; index++)
            {
                bool used = false; foreach (var entry in visible) if (entry.InventoryIndex == index) { used = true; break; }
                if (used) continue;
                visible.Add(new BagEntry { InventoryIndex = index, Item = runState.UnsortedItems[index] }); layout.Add();
            }
        }
        private void UpdateDrag()
        {
            var mouse = Mouse.current; if (mouse == null) return;
            var point = MousePosition - BagOrigin;
            if (mouse.leftButton.wasPressedThisFrame) layout.Grab(point);
            if (layout.Held < 0) return;
            layout.MoveHeld(point);
            if (!mouse.leftButton.wasReleasedThisFrame) return;
            int held = layout.Held; var entry = visible[held];
            Vector2 centre = BagOrigin + layout.Position(held); bool dropped = false, sorted = false;
            for (int bin = 0; bin < Bins.Length; bin++)
            {
                if (!BinRect(bin).Contains(centre)) continue;
                dropped = true;
                lastSortCorrect = runState.TrySortItem(entry.InventoryIndex, Bins[bin]); sorted = lastSortCorrect;
                flashingBin = bin; binFlashUntil = Time.unscaledTime + 1;
                if (!sorted) feedback = runState.LastRecyclingMessage ?? entry.Item.DisplayName + " belongs in " + BinNames[(int)entry.Item.Category] + ". Returned to the bag.";
                else feedback = runState.LastRecyclingMessage;
                GameFeedback.Play(sorted ? "sort" : "error"); GameFeedback.Notify(feedback); break;
            }
            if (sorted)
            {
                visible.RemoveAt(held); layout.Remove(held);
                // Track list positions, not just IDs: repeated campaign visits may contain duplicate item IDs.
                foreach (var other in visible) if (other.InventoryIndex > entry.InventoryIndex) other.InventoryIndex--;
            }
            else
            {
                layout.Release();
                if (!dropped) feedback = "Item returned to the bag. Drag out through the top and drop into the matching bin.";
            }
            SynchronizeItems();
        }
        private static void Fill(Rect rect, Color color) => PixelUITheme.Fill(rect, color);
        private static void Outline(Rect r, Color c)
        {
            Fill(new Rect(r.x, r.y, r.width, 2), c); Fill(new Rect(r.x, r.yMax - 2, r.width, 2), c);
            Fill(new Rect(r.x, r.y, 2, r.height), c); Fill(new Rect(r.xMax - 2, r.y, 2, r.height), c);
        }
        private static GUIStyle Text(int size, bool bold = false, TextAnchor anchor = TextAnchor.UpperLeft) => PixelUITheme.Label(size, bold, anchor);
        private void OnGUI()
        {
            if(!open&&QuestEightHome2D.HasTalkPriority)return;
            bool behindDialogue=QuestTwoHome2D.DrawMenuBehindDialogue&&open;
            if ((GameFlowUI.IsBlockingGameplay&&!behindDialogue) || runState == null) return;
            var matrix = GUI.matrix; int depth = GUI.depth; var color = GUI.color;
            bool previousEnabled=GUI.enabled;if(behindDialogue)GUI.enabled=false;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            if (open) { GUI.depth = -50; DrawOverlay(); }
            else
            {

                if (IsNearby && PixelUITheme.Button(new Rect(Screen.width / Scale * .5f - 200, Screen.height / Scale - 88, 400, 48), "Open recycling station (E)", 21)) Open();
            }
            GUI.color = color; GUI.matrix = matrix; GUI.depth = depth;GUI.enabled=previousEnabled;
        }
        private void DrawLooseItem(int index)
        {
            Vector2 centre = BagOrigin + layout.Position(index);
            var rect = new Rect(centre.x - 40, centre.y - 40, 80, 80);
            var item = visible[index].Item;
            if (art != null) RecyclingStationArt.Draw(rect, art.trash, art.TrashUV(item));
            else GameLocalization.Label(rect, "?", Text(30, true, TextAnchor.MiddleCenter));
        }
        private void DrawOverlay()
        {
            var panel = Panel;
            Fill(new Rect(0, 0, Screen.width / Scale, Screen.height / Scale), new Color(0, 0, 0, .55f)); PixelUITheme.Panel(panel);
            GameLocalization.Label(new Rect(panel.x + 28, panel.y + 14, 800, 38), "RECYCLING STATION", Text(27, true));
            if (PixelUITheme.Button(new Rect(panel.xMax - 116, panel.y + 18, 88, 34), "Close")) { Close(); return; }
            if(runState.AutosorterBuilt)
            {
                bool enabled=GUI.enabled;GUI.enabled=layout.Held<0&&visible.Count>0;
                if(PixelUITheme.Button(new Rect(panel.xMax-312,panel.y+18,180,34),"Auto Sort (up to 5)",16))AutoSortDisplayedBatch();
                GUI.enabled=enabled;
            }
            for (int i = 0; i < Bins.Length; i++)
            {
                var image = BinImageRect(i);
                if (art != null) RecyclingStationArt.Draw(image, art.bins, art.BinUV(i));
                else { PixelUITheme.Slot(image); GameLocalization.Label(image, BinNames[i], Text(17, true, TextAnchor.MiddleCenter)); }
                GameLocalization.Label(new Rect(image.x, panel.y + 374, image.width, 24), BinNames[i], Text(17, true, TextAnchor.MiddleCenter));
                var bar = new Rect(image.x + 20, panel.y + 404, image.width - 40, 22);
                if(Bins[i]==WasteCategory.Other)
                    GameLocalization.Label(bar,"Recycling points: "+runState.CleanupPoints,Text(17,true,TextAnchor.MiddleCenter));
                else
                {
                    PixelUITheme.Progress(bar, runState.RecyclingFill(Bins[i]) / (float)PrototypeRunState.RecyclingBinCapacity);
                    GameLocalization.Label(bar, runState.RecyclingFill(Bins[i]) + " / " + PrototypeRunState.RecyclingBinCapacity, Text(16, true, TextAnchor.MiddleCenter));
                }
                int pending = runState.PendingRecyclingRewards(Bins[i]);
                DrawRewardPreview(image,i,pending);
                bool hover = layout.Held >= 0 && BinRect(i).Contains(BagOrigin + layout.Position(layout.Held));
                if (hover || (flashingBin == i && Time.unscaledTime < binFlashUntil)) Outline(BinRect(i), hover ? new Color(1, .85f, .38f) : lastSortCorrect ? Color.green : new Color(1, .35f, .25f));
            }
            if (art != null) RecyclingStationArt.Draw(BagRect, art.bag, new Rect(0, 0, 1, 1));
            for (int i = 0; i < visible.Count; i++) if (i != layout.Held) DrawLooseItem(i);
            // The held item stays at its physical contact position; no duplicate cursor ghost.
            if (layout.Held >= 0 && layout.Held < visible.Count) DrawLooseItem(layout.Held);
            if(QuestTwoHome2D.HighlightBag)Outline(BagRect,new Color(.2f,.85f,1));
            int guideBin=QuestTwoHome2D.HighlightBin;
            if(QuestTwoHome2D.SortingActive&&visible.Count>0)
            {int selected=layout.Held>=0?layout.Held:0;guideBin=(int)visible[selected].Item.Category;}
            if(guideBin>=0&&guideBin<Bins.Length)Outline(BinRect(guideBin),new Color(.2f,.85f,1));
            if(!string.IsNullOrEmpty(feedback))GameLocalization.Label(new Rect(panel.x + 180, panel.y + 738, 880, 32), feedback, Text(16, false, TextAnchor.MiddleCenter));
            GameLocalization.Label(new Rect(panel.x + 28, panel.y + 738, 145, 26), "E / Esc: close", Text(15));
        }
        private void DrawRewardPreview(Rect image,int index,int pending)
        {
            float y=Panel.y+431;
            if(Bins[index]==WasteCategory.Organic)
            {
                treeArt?.DrawItem(new Rect(image.center.x-14,y,28,28),false);
            }
            else if(Bins[index]!=WasteCategory.Other)
            {
                int first=Bins[index]==WasteCategory.Recyclable?1:2,second=Bins[index]==WasteCategory.Recyclable?0:3;
                materialArt?.DrawMaterial(new Rect(image.center.x-32,y,28,28),first);
                materialArt?.DrawMaterial(new Rect(image.center.x+4,y,28,28),second);
            }
            if(Bins[index]==WasteCategory.Other&&runState.PendingOtherWasteItems>0)
                GameLocalization.Label(new Rect(image.x,y+25,image.width,20),"Saved item credits: "+runState.PendingOtherWasteItems,Text(12,true,TextAnchor.MiddleCenter));
            else if(pending>0)GameLocalization.Label(new Rect(image.x,y+25,image.width,20),"Queued outputs: "+pending,Text(12,true,TextAnchor.MiddleCenter));
        }
        private void AutoSortDisplayedBatch()
        {
            if(!open||!runState.AutosorterBuilt||layout.Held>=0||lastAutoSortFrame==Time.frameCount)return;
            lastAutoSortFrame=Time.frameCount;SynchronizeItems();
            // Descending original indices stay valid as successful records are removed.
            // Replenish only once, after this immutable displayed-batch snapshot finishes.
            var batch=new List<BagEntry>(visible);batch.Sort((a,b)=>b.InventoryIndex.CompareTo(a.InventoryIndex));
            int sorted=0;
            foreach(var entry in batch)
            {
                if(entry.InventoryIndex>=runState.UnsortedCount||!SameItem(entry.Item,runState.UnsortedItems[entry.InventoryIndex]))continue;
                if(runState.TrySortItem(entry.InventoryIndex,entry.Item.Category))sorted++;
            }
            visible.Clear();layout.Clear();SynchronizeItems();
            feedback="Auto Sort: "+sorted+" / "+batch.Count+" displayed items sorted. "+
                (sorted<batch.Count?"Blocked items kept. ":"")+(runState.UnsortedCount>0?"Press again for the next batch.":"All trash sorted.");
            GameFeedback.Play(sorted>0?"sort":"error");GameFeedback.Notify(feedback);
        }
    }
}

