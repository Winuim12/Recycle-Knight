using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;

[InitializeOnLoad]
public static class QuestSevenDebugTools
{
    private const string Menu="Recycle Knight/Debug/Quest 7/";
    private static bool pendingMove;private static double deadline;
    private static bool AtHome=>EditorApplication.isPlaying&&SceneManager.GetActiveScene().name=="HCMUTHome";
    static QuestSevenDebugTools()=>EditorApplication.update+=FinishLoad;
    [MenuItem(Menu+"Start Quest at Bus (Isolated Save)",false,1)]
    public static void StartQuest()=>Preview(0);
    [MenuItem(Menu+"Preview Already Cleared Map 2 (Isolated Save)",false,2)]
    public static void Completed()=>Preview(1);
    [MenuItem(Menu+"Preview Map 2 Unlocked When Quest 6 Appears (Isolated Save)",false,3)]
    public static void EarlyUnlock()=>Preview(2);
    [MenuItem(Menu+"Preview Map 2 Locked Before Quest 6 (Isolated Save)",false,4)]
    public static void Locked()=>Preview(3);
    private static void Preview(int variant)
    {
        if(!EditorApplication.isPlaying)return;
        RecyclingDebugTools.BeginIsolatedSession();var state=PrototypeRunState.GetOrCreate();state.NewCampaign(state.FemalePlayer);
        var save=state.Capture();var g=save.guidance;
        g.arrived=g.companionParked=g.briefed=g.tutorialDone=true;
        g.map1Runs=2;g.recyclingQuestStep=6;g.specialistQuestStep=6;
        g.treeQuestStep=4;g.treeUnlocked=g.craftingUnlocked=true;save.treeRestored=true;
        g.craftingQuestStep=variant==3?3:4;
        g.autosorterQuestStep=variant>=2?0:6;
        save.map1=true;save.map2=variant==1;save.autosorterBuilt=variant<2;
        g.autosorterUnlocked=save.autosorterBuilt;g.map2Unlocked=false;
        if(variant==3)save.backpack=new[]{new BackpackItem{id="plastic-tube",name="Plastic tube",kind="weapon",quantity=1}};
        state.Restore(save);state.Save();GameFlowUI.PrepareVerification();GameFlowUI.SuppressStory=false;
        pendingMove=true;deadline=EditorApplication.timeSinceStartup+30;SceneManager.LoadScene("HCMUTHome");
    }
    private static void FinishLoad()
    {
        if(!pendingMove)return;
        if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup>deadline){pendingMove=false;return;}
        if(!AtHome||UnityEngine.Object.FindAnyObjectByType<QuestSevenHome2D>()==null)return;
        if(TryMoveToBus()){pendingMove=false;GameFeedback.Notify("DEBUG Quest 7: focus Game view, press E at the bus and inspect Map 2.");}
    }
    [MenuItem(Menu+"Move Player to Bus",false,20)]
    public static void Move()=>TryMoveToBus();
    private static bool TryMoveToBus()
    {
        if(!AtHome||GameFlowUI.IsBlockingGameplay)return false;
        var player=UnityEngine.Object.FindAnyObjectByType<PlayerMovement2D>();var bus=UnityEngine.Object.FindAnyObjectByType<HomeBusStop2D>();
        if(player==null||bus==null||!player.enabled||player.ActionLocked)return false;
        var route=new GuideRoute2D(player.transform,player.transform);
        if(!route.FindFree(bus.transform.position,out var point))return false;
        RecyclingDebugTools.BeginIsolatedSession();player.transform.position=point;
        var body=player.GetComponent<Rigidbody2D>();if(body!=null){body.position=point;body.linearVelocity=Vector2.zero;}
        Physics2D.SyncTransforms();return true;
    }
    [MenuItem(Menu+"Simulate Map 2 Victory (Debug Only)",false,21)]
    public static void Win()
    {
        if(!CanSimulate())return;RecyclingDebugTools.BeginIsolatedSession();
        PrototypeRunState.GetOrCreate().StoreCompletedRun(new List<CleanupProgress2D.CollectedWaste>(),"PrototypeMap2");
        GameFeedback.Notify("DEBUG: Map 2 victory recorded. Quest 7 is complete.");
    }
    [MenuItem(Menu+"Simulate Map 2 Defeat (Debug Only)",false,22)]
    public static void Defeat()
    {
        if(!CanSimulate())return;RecyclingDebugTools.BeginIsolatedSession();
        PrototypeRunState.GetOrCreate().StoreDefeatedRun(new List<CleanupProgress2D.CollectedWaste>(),"PrototypeMap2");
        GameFeedback.Notify("DEBUG: Map 2 defeat recorded. Quest 7 remains pending.");
    }
    [MenuItem(Menu+"End Preview and Restore Campaign",false,40)]
    public static void End(){pendingMove=false;QuestOneDebugTools.EndPreview();}
    [MenuItem(Menu+"Start Quest at Bus (Isolated Save)",true)]
    [MenuItem(Menu+"Preview Already Cleared Map 2 (Isolated Save)",true)]
    [MenuItem(Menu+"Preview Map 2 Unlocked When Quest 6 Appears (Isolated Save)",true)]
    [MenuItem(Menu+"Preview Map 2 Locked Before Quest 6 (Isolated Save)",true)]
    [MenuItem(Menu+"End Preview and Restore Campaign",true)]
    private static bool CanPreview()=>EditorApplication.isPlaying;
    [MenuItem(Menu+"Move Player to Bus",true)]
    private static bool CanMove()=>AtHome&&!GameFlowUI.IsBlockingGameplay;
    [MenuItem(Menu+"Simulate Map 2 Victory (Debug Only)",true)]
    [MenuItem(Menu+"Simulate Map 2 Defeat (Debug Only)",true)]
    private static bool CanSimulate()=>AtHome&&PrototypeRunState.GetOrCreate().Guidance.autosorterQuestStep>=6&&
        !PrototypeRunState.GetOrCreate().Map2Completed;
}
