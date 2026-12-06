using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using RecycleKnight.Prototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Automated live flow. Test traversal positions the player; it never writes quest steps.
// Combat sweeps use damage/collection handlers, not a claim of a human difficulty playthrough.
[InitializeOnLoad]
public static class FinalBatchCampaignVerification
{
    const string Key="RK.FinalBatch",Dir="docs/reports/final-batch-2026-11-02/";
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static Stack<IEnumerator> work;
    static int frame=-1,checks;
    static string stage;
    static double limit;
    static bool running;
    static readonly List<string> log=new List<string>();
    static PrototypeRunState S=>PrototypeRunState.GetOrCreate();
    static PlayerMovement2D P=>SceneReferences.Find<PlayerMovement2D>();
    static T Find<T>() where T:Component=>Object.FindAnyObjectByType<T>();
    static T Get<T>(object o,string key)=>(T)o.GetType().GetField(key,F).GetValue(o);
    static void Set(object o,string key,object value)=>o.GetType().GetField(key,F).SetValue(o,value);
    static object Call(object o,string key,params object[] args)=>o.GetType().GetMethod(key,F).Invoke(o,args);
    static FinalBatchCampaignVerification()
    {
        EditorApplication.update+=Tick;
        EditorApplication.playModeStateChanged+=s=>
        {
            if(!SessionState.GetBool(Key,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode)
            {work=new Stack<IEnumerator>();work.Push(RunCampaigns());running=true;frame=-1;}
            if(s==PlayModeStateChange.EnteredEditMode)
            {SessionState.SetBool(Key,false);running=false;Application.runInBackground=SessionState.GetBool(Key+"bg",false);RestorePrefs();}
        };
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Isolate(){if(SessionState.GetBool(Key,false))RecyclingDebugTools.BeginIsolatedSession();}
    static void RestorePrefs()
    {
        const string seen="RecycleKnight.OpeningComic.v1.Seen";
        if(SessionState.GetBool(Key+"hadSeen",false))PlayerPrefs.SetInt(seen,SessionState.GetInt(Key+"seen",0));
        else PlayerPrefs.DeleteKey(seen);
        PlayerPrefs.Save();
    }
    public static string Run(bool resumeMale=false)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first");
        Directory.CreateDirectory(Dir);log.Clear();checks=0;stage="startup";
        SessionState.SetBool(Key+"bg",Application.runInBackground);
        SessionState.SetBool(Key+"hadSeen",PlayerPrefs.HasKey("RecycleKnight.OpeningComic.v1.Seen"));
        SessionState.SetInt(Key+"seen",PlayerPrefs.GetInt("RecycleKnight.OpeningComic.v1.Seen",0));
        SessionState.SetBool(Key+"resumeMale",resumeMale);SessionState.SetBool(Key,true);Application.runInBackground=true;
        File.WriteAllText(Dir+"campaign.txt","RUNNING\n");
        EditorApplication.isPlaying=true;return "Started isolated live campaign verification";
    }
    static void Tick()
    {
        if(!running||!EditorApplication.isPlaying)return;
        EditorApplication.QueuePlayerLoopUpdate();
        if(frame==Time.frameCount)return;frame=Time.frameCount;
        try
        {
            if(work.Count==0){Finish("PASS");return;}
            var top=work.Peek();
            if(!top.MoveNext()){work.Pop();return;}
            if(top.Current is IEnumerator child)work.Push(child);
        }
        catch(Exception error){Finish("FAIL "+stage+": "+error);}
    }
    static void Note(string text)
    {stage=text;log.Add(text+" [frame="+Time.frameCount+"]");File.WriteAllLines(Dir+"campaign.txt",log);}
    static void Require(bool value,string message){checks++;if(!value)throw new Exception(message);}
    static void Finish(string status)
    {
        log.Add(status+" assertions="+checks);File.WriteAllLines(Dir+"campaign.txt",log);
        running=false;KeyboardState state=new KeyboardState();if(Keyboard.current!=null)InputSystem.QueueStateEvent(Keyboard.current,state);
        Time.timeScale=1;EditorApplication.isPlaying=false;
    }
    static IEnumerator Wait(Func<bool> ready,string description,double seconds=30,Action tick=null)
    {
        limit=EditorApplication.timeSinceStartup+seconds;
        while(!ready())
        {if(EditorApplication.timeSinceStartup>limit)throw new Exception("Timed out: "+description);tick?.Invoke();yield return null;}
        yield return null;
    }
    static IEnumerator Delay(float seconds){float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)yield return null;}
    static IEnumerator Press(Key key)
    {InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));yield return null;yield return null;InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return null;yield return null;}
    static void Move(Vector3 point)
    {P.transform.position=point;var b=P.GetComponent<Rigidbody2D>();if(b!=null){b.position=point;b.linearVelocity=Vector2.zero;}Physics2D.SyncTransforms();}
    static StationGuideNPC2D Guide(StationGuideNPC2D.GuideRole role)=>Object.FindObjectsByType<StationGuideNPC2D>().First(x=>x.role==role);
    static void Near(Transform actor)
    {
        var home=Find<QuestOneHome2D>();var desired=actor.position+Vector3.down*.85f;
        Move(home!=null?(Vector3)Call(home,"FreePoint",desired):desired);
    }
    static IEnumerator Dialogue()
    {
        yield return Wait(()=>QuestDialogueUI.IsOpen,"dialogue starts",10);
        var ui=Find<QuestDialogueUI>();var script=Get<QuestDialogueUI.Line[]>(ui,"lines");
        while(QuestDialogueUI.IsOpen&&ReferenceEquals(script,Get<QuestDialogueUI.Line[]>(ui,"lines")))
        {Set(ui,"started",Time.unscaledTime-100);yield return Press(UnityEngine.InputSystem.Key.Enter);}
        yield return Delay(.08f);
    }
    static IEnumerator Talk(StationGuideNPC2D npc)
    {Near(npc.transform);yield return Delay(.12f);yield return Press(UnityEngine.InputSystem.Key.E);yield return Dialogue();}
    static IEnumerator HomeReady()
    {yield return Wait(()=>SceneManager.GetActiveScene().name=="HCMUTHome"&&!TravelTransitionUI.IsLoading&&Find<QuestSixHome2D>()!=null&&!QuestOneController.CinematicActive,"home arrival and quest bootstrap",50);yield return Delay(.2f);}
    static IEnumerator Bus(int stop)
    {
        var bus=Find<HomeBusStop2D>();Move(bus.transform.position);yield return Delay(.3f);
        yield return Press(UnityEngine.InputSystem.Key.E);Require(bus.IsMenuOpen,"E opens bus menu");
        Call(bus,"SelectStop",stop);Call(bus,"TravelSelected");
        yield return Wait(()=>HomeBusJourney2D.IsActive,"forced bus journey starts",5);
        Require(P.ActionLocked||!P.enabled,"boarding locks player");
        var destination=BusDestinationMenu.SceneFor(stop);
        yield return Wait(()=>SceneManager.GetActiveScene().name==destination&&!TravelTransitionUI.IsLoading,"bus arrives "+destination,45);
        yield return Delay(.3f);Require(P.GetComponent<ModularStudentRig2D>()!=null,"destination modular player");
    }
    static IEnumerator Pickup(WasteItem2D item)
    {
        var point=item.transform.position;Move(point+Vector3.down*.5f);yield return null;
        Require(P.GetComponent<PlayerCollect2D>().TryBegin(item),"pickup begins "+item.name);
        yield return Wait(()=>!P.GetComponent<PlayerCollect2D>().IsCollecting,"pickup finishes",5);
    }
    static IEnumerator Tutorial()
    {
        var t=Find<MapOneTutorial2D>();Require(t!=null,"first Map1 tutorial installed");
        Require(Find<ProceduralCleanupMap2D>().Layout.Seed==1701,"first map fixed seed");
        yield return Dialogue();Move(P.transform.position+Vector3.right*1);yield return Dialogue();
        var item=Get<WasteItem2D>(t,"firstTrash");Require(item!=null,"tutorial trash created");yield return Pickup(item);
        yield return Dialogue();yield return Dialogue();
        var practice=Get<TargetHealth2D>(t,"practice");Require(practice!=null&&practice.MaximumHealth==1,"practice enemy exactly 1 HP");
        Move(practice.transform.position+Vector3.left*.5f);P.Face(Vector2.right);yield return null;
        yield return Press(UnityEngine.InputSystem.Key.Space);yield return Wait(()=>practice==null||practice.CurrentHealth==0,"practice punch",5);
        yield return Dialogue();yield return Wait(()=>!MapOneTutorial2D.IsRunning,"tutorial completion");
        Require(S.Guidance.tutorialDone,"tutorial saved");
        Require(Find<CleanupProgress2D>().TotalEnemies==5,"tutorial substitutes enemy rather than adding sixth");
    }
    static void DisableEnemies()
    {foreach(var e in Object.FindObjectsByType<MeleeEnemy2D>())e.enabled=false;foreach(var e in Object.FindObjectsByType<RangedEnemy2D>())e.enabled=false;}
    static IEnumerator DefeatReturn()
    {
        DisableEnemies();var progress=Find<CleanupProgress2D>();
        if(progress.Bag.Count==0)yield return Pickup(Object.FindObjectsByType<WasteItem2D>().First());
        int bag=progress.Bag.Count,before=S.UnsortedCount,runs=S.Guidance.map1Runs;
        P.GetComponent<PlayerHealth2D>().TakeDamage(100000);
        Require(P.GetComponent<PlayerHealth2D>().IsDefeated,"defeat applied");
        Require(S.UnsortedCount==before+bag&&S.Guidance.map1Runs==runs+1,"defeat retains trash and records one run");
        progress.BankVisit(false);Require(S.UnsortedCount==before+bag,"repeated bank cannot duplicate trash");
        yield return Wait(()=>P.GetComponent<PlayerHealth2D>().DefeatAnimationFinished,"collapse finishes",5);
        GameFlowUI.GoHome();yield return HomeReady();
    }
    static IEnumerator FollowUntil(Func<bool> done,string description)
    {
        // Teleporting a test follower into a tight corner must not manufacture a
        // player blockage. Scenery footprints remain solid throughout this route test.
        var colliders=P.GetComponentsInChildren<Collider2D>();var triggers=colliders.Select(c=>c.isTrigger).ToArray();
        foreach(var c in colliders)c.isTrigger=true;
        yield return Wait(done,description,100,()=>
        {
            var an=Guide(StationGuideNPC2D.GuideRole.Recycling);
            if(!QuestDialogueUI.IsOpen)Near(an.transform);
        });
        for(int i=0;i<colliders.Length;i++)if(colliders[i]!=null)colliders[i].isTrigger=triggers[i];
    }
    static IEnumerator ContinueHome()
    {
        var before=JsonUtility.ToJson(S.Capture());S.Save();Require(GameSave.TryLoad(out var saved,out var message),"checkpoint saved: "+message);
        Require(JsonUtility.ToJson(saved)==before,"save reload matches checkpoint");
        SceneManager.LoadScene("TitleMenu");yield return Delay(.3f);OpeningComicUI.CloseForVerification();
        Call(Find<GameFlowUI>(),"StartCampaign",true);yield return HomeReady();
        Require(S.Guidance.version==1,"Continue preserves guided campaign");
        var after=S.Capture();
        Require(after.femalePlayer==saved.femalePlayer&&after.points==saved.points&&after.bag.Length==saved.bag.Length,"Continue preserves identity, points and trash");
        Require(after.fertilizer==saved.fertilizer&&after.goldenApples==saved.goldenApples&&after.diamondApples==saved.diamondApples&&after.appleHealthBonus==saved.appleHealthBonus,"Continue preserves tree resources and permanent health");
        foreach(var item in saved.backpack)Require(S.Inventory.Quantity(item.id,item.kind,item.variant??"")==item.quantity,"Continue preserves backpack "+item.id);
        Require(after.guidance.recyclingQuestStep==saved.guidance.recyclingQuestStep&&after.guidance.craftingQuestStep==saved.guidance.craftingQuestStep&&after.guidance.autosorterQuestStep>=saved.guidance.autosorterQuestStep,"Continue preserves quest checkpoints");
    }
    static IEnumerator ManualSort()
    {
        var station=Find<HomeStation2D>();if(!station.IsOpen)Require(station.OpenForGuide(),"recycling opens for practice");
        yield return null;
        var items=Get<IList>(station,"visible");Require(items.Count>0,"bag has loose items");
        var entry=items[0];int index=(int)entry.GetType().GetField("InventoryIndex").GetValue(entry);
        var category=S.UnsortedItems[index].Category;
        var layout=Get<RecyclingBagLayout>(station,"layout");var origin=(Vector2)station.GetType().GetProperty("BagOrigin",F).GetValue(station);
        float scale=(float)station.GetType().GetProperty("Scale",F).GetValue(station);
        var from=origin+layout.Position(0);var target=((Rect)Call(station,"BinRect",(int)category)).center;
        int before=S.UnsortedCount;
        yield return MouseAt(from,scale,true);yield return MouseAt(new Vector2(from.x,origin.y-150),scale,true);
        yield return MouseAt(target,scale,true);yield return MouseAt(target,scale,false);
        Require(S.UnsortedCount==before-1,"manual drag sorts one correct item");
    }
    static IEnumerator MouseAt(Vector2 p,float scale,bool held)
    {InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=new Vector2(p.x*scale,Screen.height-p.y*scale),buttons=(ushort)(held?1:0)});yield return null;yield return null;}
    static IEnumerator Forge()
    {
        var c=Find<CraftingStation2D>();Move(c.InteractionPoint+Vector2.down*.85f);yield return Delay(.1f);yield return Press(UnityEngine.InputSystem.Key.E);
        Require(c.IsOpen,"E opens crafting");
        if(S.Guidance.craftingQuestStep==1)yield return Dialogue();
        float scale=(float)c.GetType().GetProperty("Scale",F).GetValue(c);
        var table=((Rect)c.GetType().GetProperty("Table",F).GetValue(c)).center;
        for(int i=0;i<2;i++)
        {var source=((Rect)Call(c,"MaterialRect",i)).center;yield return MouseAt(source,scale,true);yield return MouseAt(table,scale,true);yield return MouseAt(table,scale,false);}
        Require(((int[])Get<int[]>(c,"placed"))[0]==1&&Get<int[]>(c,"placed")[1]==1,"drag reserves exact tube materials");
        int p=S.Inventory.Quantity("recycled-plastic","material"),a=S.Inventory.Quantity("aluminum-foil","material");
        Call(c,"Strike",table);float start=Get<float>(c,"forgingProgress");yield return Delay(.3f);
        Require(Get<float>(c,"forgingProgress")<start,"forging progress decays without hammering");
        int before=S.Inventory.Quantity("plastic-tube","weapon");
        for(int i=0;i<18&&S.Inventory.Quantity("plastic-tube","weapon")==before;i++)
        {Call(c,"Strike",table);yield return Delay(.11f);}
        Require(S.Inventory.Quantity("plastic-tube","weapon")==before+1,"continuous hammering creates one tube");
        Require(S.Inventory.Quantity("recycled-plastic","material")==p-1&&S.Inventory.Quantity("aluminum-foil","material")==a-1,"forging conserves exact costs");
        yield return Press(UnityEngine.InputSystem.Key.E);Require(!c.IsOpen&&P.enabled,"craft close restores control");
    }
    static IEnumerator SweepMap()
    {
        DisableEnemies();var progress=Find<CleanupProgress2D>();int enemies=progress.TotalEnemies;
        foreach(var enemy in Object.FindObjectsByType<TargetHealth2D>())enemy.TakeDamage(enemy.CurrentHealth);
        Require(!progress.IsMapComplete,"pending trash prevents premature completion");
        yield return Wait(()=>progress.PendingDrops==0,"all scheduled drops materialize",15);
        Require(progress.TotalEnemies==enemies&&progress.RemainingEnemies==0,"enemy goals resolved");
        foreach(var item in Object.FindObjectsByType<WasteItem2D>())
        {Require(progress.TryCollect(item),"registered ground/drop collectible");Object.Destroy(item.gameObject);}
        yield return null;Require(progress.IsMapComplete,"enemy plus trash goals complete");
        yield return Press(UnityEngine.InputSystem.Key.E);yield return HomeReady();
    }
    static IEnumerator RunCampaigns()
    {
        yield return Delay(.3f);UnityEditor.EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        foreach(bool female in new[]{false,true})
        {
            bool resume=!female&&SessionState.GetBool(Key+"resumeMale",false);
            if(resume)
            {
                Note("MALE Continue from verified Quest4 checkpoint");
                S.Restore(JsonUtility.FromJson<CampaignSave>(File.ReadAllText(Dir+"quest4-progress-save.json")));S.Save();
                SceneManager.LoadScene("TitleMenu");yield return Delay(.3f);OpeningComicUI.CloseForVerification();GameFlowUI.SuppressStory=false;
                Call(Find<GameFlowUI>(),"StartCampaign",true);yield return HomeReady();
            }
            else
            {
            Note((female?"FEMALE":"MALE")+" New Game / opening / arrival");
            SceneManager.LoadScene("TitleMenu");yield return Delay(.3f);OpeningComicUI.CloseForVerification();
            var app=Find<GameFlowUI>();GameFlowUI.SuppressStory=false;Set(app,"selectedFemale",female);Call(app,"StartCampaign",false);
            Require(OpeningComicUI.IsOpen,"New Game opens the comic");
            yield return Delay(.12f);Call(Find<OpeningComicUI>(),"Skip");
            yield return HomeReady();Require(S.FemalePlayer==female,"selected identity persisted");
            Require(!S.Map1Available&&!QuestOneController.CanUse("crafting"),"new campaign gates locked");
            var an=Guide(StationGuideNPC2D.GuideRole.Recycling);
            yield return Talk(an);Require(S.Guidance.briefed&&S.Guidance.companionParked&&S.Map1Available,"Q1 briefing, companion parking and unlock");
            Note("Q1 Map1 tutorial / defeat / retained bag");yield return Bus(1);yield return Tutorial();yield return DefeatReturn();
            Note("Q2 escort / recycling / inventory");yield return Talk(Guide(StationGuideNPC2D.GuideRole.Recycling));
            yield return FollowUntil(()=>S.Guidance.recyclingQuestStep>=2,"An reaches recycling without cutting scenery");yield return Dialogue();
            Require(S.Guidance.recyclingQuestStep==3,"Q2 inventory checkpoint");Find<HomeStation2D>().CloseForGuide();
            Move(new Vector3(-12,0));yield return Delay(.15f);yield return Press(UnityEngine.InputSystem.Key.E);Require(PlayerInventoryUI.IsOpen,"home E opens inventory away from stations");
            yield return Press(UnityEngine.InputSystem.Key.E);yield return Wait(()=>S.Guidance.recyclingQuestStep==4,"inventory lesson observed");
            yield return Talk(Guide(StationGuideNPC2D.GuideRole.Recycling));yield return ManualSort();yield return Dialogue();
            Require(S.Guidance.recyclingQuestStep==6,"Q2 completion saved");yield return ContinueHome();
            Note("second Map1 run / Q3 specialist escorts");yield return Bus(1);Require(!MapOneTutorial2D.IsRunning,"tutorial not repeated");yield return DefeatReturn();
            yield return Talk(Guide(StationGuideNPC2D.GuideRole.Recycling));
            yield return FollowUntil(()=>QuestDialogueUI.IsOpen,"Bình introduction");yield return Dialogue();
            yield return FollowUntil(()=>QuestDialogueUI.IsOpen,"Châu introduction");yield return Dialogue();
            Move(new Vector3(-30,-30));yield return Wait(()=>S.Guidance.specialistQuestStep==6,"An returns alone to bins",100);
            Require(S.Guidance.treeUnlocked&&S.Guidance.craftingUnlocked,"Q4/Q5 parallel unlock");
            }
            Note("Q4 cleaning / fertilizer / golden-to-diamond");
            if(S.Guidance.treeQuestStep==0)yield return Talk(Guide(StationGuideNPC2D.GuideRole.Tree));
            var tree=Find<MagicalTree2D>();Move(tree.transform.position+Vector3.down*1.6f);yield return Delay(.15f);
            if(!S.TreeRestored)
            {
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(UnityEngine.InputSystem.Key.E));yield return Wait(()=>S.TreeRestored,"hold E cleans tree",8);
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return Dialogue();
            }
            if(S.Fertilizer<10)RecyclingDebugTools.AddFertilizer();
            InputSystem.QueueStateEvent(Mouse.current,new MouseState{buttons=2});yield return null;yield return null;
            InputSystem.QueueStateEvent(Mouse.current,new MouseState());yield return null;
            var care=P.GetComponent<PlayerFertilize2D>();Require(care!=null&&care.IsPlaying,"right-click creates modular fertilizer action");
            yield return Wait(()=>!care.IsPlaying,"fertilizer finishes",5);
            Require(S.GoldenApples==1&&S.Guidance.treeQuestStep==3,"first fertilizer reward / Q4 checkpoint");
            yield return Talk(Guide(StationGuideNPC2D.GuideRole.Tree));Require(S.Guidance.treeQuestStep==4,"Q4 complete");
            for(int i=1;i<10;i++){Move(tree.transform.position+Vector3.down*1.6f);Require(care.Begin(tree),"repeat fertilizer starts");yield return Wait(()=>!care.IsPlaying,"repeat fertilizer finishes",5);}
            Require(S.DiamondTree&&S.GoldenApples==9&&S.DiamondApples==1,"tenth application upgrades with first diamond");
            int hp=S.AppleHealthBonus;Require(S.TryConsumeDiamondApple()&&S.AppleHealthBonus==hp+5,"diamond apple permanent +5HP");
            yield return ContinueHome();Require(S.DiamondTree&&S.TreeFertilizerApplications==10,"tree persists through Continue");
            Note("Q5 actual material drag / decay / forge");CraftingDebugTools.Grant();
            yield return Talk(Guide(StationGuideNPC2D.GuideRole.Crafting));yield return Forge();
            yield return Talk(Guide(StationGuideNPC2D.GuideRole.Crafting));Require(S.Guidance.craftingQuestStep==4,"Q5 complete");
            Note("Map1 success / Q6 material hand-in / machine routes");yield return Bus(1);yield return SweepMap();
            Require(S.Map1Completed&&S.Map2Available,"Map2 unlocks when Map1 won and Q6 available");
            yield return Talk(Guide(StationGuideNPC2D.GuideRole.Crafting));
            Near(Guide(StationGuideNPC2D.GuideRole.Crafting).transform);yield return Press(UnityEngine.InputSystem.Key.E);
            yield return Wait(()=>S.Guidance.autosorterQuestStep>=2,"machine materials accepted",8);
            int plastic=S.Inventory.Quantity("recycled-plastic","material");yield return ContinueHome();
            Require(S.Inventory.Quantity("recycled-plastic","material")==plastic,"Continue doesn't re-charge accepted materials");
            Move(new Vector3(-30,-30));yield return Wait(()=>S.Guidance.autosorterQuestStep==4,"Châu walks and builds machine",100);
            Require(S.AutosorterBuilt,"machine built");yield return Talk(Guide(StationGuideNPC2D.GuideRole.Crafting));
            Move(new Vector3(-30,-30));yield return Wait(()=>S.Guidance.autosorterQuestStep==6,"Châu returns to forge",100);
            Note("Q7 Map2 success / Q8 briefing / boss");yield return Bus(2);yield return SweepMap();
            Require(S.Map2Completed&&!BusDestinationMenu.Available(3,S),"Map2 complete but boss still locked before briefing");
            yield return Talk(Guide(StationGuideNPC2D.GuideRole.Recycling));Require(S.Guidance.bossBriefed&&BusDestinationMenu.Available(3,S),"Q8 unlocks boss");
            yield return Bus(3);var boss=Find<BossEnemy2D>();Require(boss!=null,"boss exists");
            boss.GetComponent<TargetHealth2D>().TakeDamage(200);yield return Delay(2.6f);
            Require(S.BossDefeated,"boss victory saved");yield return Press(UnityEngine.InputSystem.Key.E);Require(EndingComicUI.IsOpen,"E opens ending after collapse");
            var ending=Find<EndingComicUI>();
            for(int page=0;page<3;page++){yield return Delay(page==0?3.3f:page==1?2.3f:1.3f);yield return Press(UnityEngine.InputSystem.Key.Enter);}
            yield return HomeReady();Require(S.BossDefeated,"ending returns home with victory retained");
            Note((female?"FEMALE":"MALE")+" campaign flow PASS");
        }
    }
}


