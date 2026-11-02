using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;

// All mutations are Editor-only and reuse the shared isolated campaign snapshot.
[InitializeOnLoad]
public static class QuestEightDebugTools
{
    private const string Menu="Recycle Knight/Debug/Quest 8/";
    private static bool pendingMove,moveToBus;
    private static double deadline;
    private static bool AtHome=>EditorApplication.isPlaying&&SceneManager.GetActiveScene().name=="HCMUTHome";
    static QuestEightDebugTools()=>EditorApplication.update+=FinishLoad;

    [MenuItem(Menu+"Start An Briefing (Isolated Save)",false,1)]
    public static void StartBriefing()=>Preview(0);
    [MenuItem(Menu+"Preview Boss Unlocked at Bus (Isolated Save)",false,2)]
    public static void Unlocked()=>Preview(1);
    [MenuItem(Menu+"Preview Completed Quest (Isolated Save)",false,3)]
    public static void Completed()=>Preview(2);
    [MenuItem(Menu+"Preview Locked Before Map 2 Victory (Isolated Save)",false,4)]
    public static void Locked()=>Preview(3);
    private static void Preview(int variant)
    {
        if(!EditorApplication.isPlaying)return;
        RecyclingDebugTools.BeginIsolatedSession();
        var state=PrototypeRunState.GetOrCreate();state.NewCampaign(state.FemalePlayer);
        var save=state.Capture();var g=save.guidance;
        g.arrived=g.companionParked=g.briefed=g.tutorialDone=true;
        g.map1Runs=2;g.recyclingQuestStep=g.specialistQuestStep=6;
        g.treeQuestStep=g.craftingQuestStep=4;g.autosorterQuestStep=6;
        g.treeUnlocked=g.craftingUnlocked=g.autosorterUnlocked=true;
        save.treeRestored=save.autosorterBuilt=save.map1=true;
        save.map2=variant!=3;save.victory=variant==2;
        g.bossBriefed=g.bossUnlocked=variant==1||variant==2;
        state.Restore(save);state.Save();GameFlowUI.PrepareVerification();GameFlowUI.SuppressStory=false;
        QueueLoad(variant!=0);
    }
    private static void QueueLoad(bool bus)
    {
        moveToBus=bus;pendingMove=true;deadline=EditorApplication.timeSinceStartup+30;
        SceneManager.LoadScene("HCMUTHome");
    }
    private static void FinishLoad()
    {
        if(!pendingMove)return;
        if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup>deadline){pendingMove=false;return;}
        if(!AtHome||UnityEngine.Object.FindAnyObjectByType<QuestEightHome2D>()==null)return;
        if(TryMove(moveToBus))
        {
            pendingMove=false;
            GameFeedback.Notify(moveToBus?"DEBUG Quest 8: press E at the bus to inspect the boss destination.":
                "DEBUG Quest 8: press E near An. Finish all four lines to unlock the boss.");
        }
    }
    [MenuItem(Menu+"Move Player to An",false,20)]
    public static void MoveAn()=>TryMove(false);
    [MenuItem(Menu+"Move Player to Bus",false,21)]
    public static void MoveBus()=>TryMove(true);
    private static bool TryMove(bool bus)
    {
        if(!AtHome||GameFlowUI.IsBlockingGameplay)return false;
        var player=UnityEngine.Object.FindAnyObjectByType<PlayerMovement2D>();
        if(player==null||!player.enabled||player.ActionLocked)return false;
        Vector3 target,face;
        if(bus)
        {
            var stop=UnityEngine.Object.FindAnyObjectByType<HomeBusStop2D>();if(stop==null)return false;
            face=target=stop.transform.position;
        }
        else
        {
            StationGuideNPC2D an=null;
            foreach(var guide in UnityEngine.Object.FindObjectsByType<StationGuideNPC2D>())
                if(guide.role==StationGuideNPC2D.GuideRole.Recycling){an=guide;break;}
            if(an==null)return false;face=an.transform.position;target=face+Vector3.down*.9f;
        }
        var route=new GuideRoute2D(player.transform,player.transform);
        if(!route.FindFree(target,out var point))return false;
        RecyclingDebugTools.BeginIsolatedSession();player.transform.position=point;
        var body=player.GetComponent<Rigidbody2D>();if(body!=null){body.position=point;body.linearVelocity=Vector2.zero;}
        player.Face(face-point);Physics2D.SyncTransforms();return true;
    }
    [MenuItem(Menu+"Reload Home and Keep Preview Progress",false,22)]
    public static void Reload()
    {
        if(!AtHome)return;
        RecyclingDebugTools.BeginIsolatedSession();QuestDialogueUI.Cancel();
        var state=PrototypeRunState.GetOrCreate();state.Save();
        GameFlowUI.PrepareVerification();GameFlowUI.SuppressStory=false;
        QueueLoad(state.Guidance.bossBriefed||state.BossDefeated);
    }
    [MenuItem(Menu+"End Preview and Restore Campaign",false,40)]
    public static void End(){pendingMove=false;QuestOneDebugTools.EndPreview();}

    [MenuItem(Menu+"Start An Briefing (Isolated Save)",true)]
    [MenuItem(Menu+"Preview Boss Unlocked at Bus (Isolated Save)",true)]
    [MenuItem(Menu+"Preview Completed Quest (Isolated Save)",true)]
    [MenuItem(Menu+"Preview Locked Before Map 2 Victory (Isolated Save)",true)]
    [MenuItem(Menu+"End Preview and Restore Campaign",true)]
    private static bool CanPreview()=>EditorApplication.isPlaying;
    [MenuItem(Menu+"Move Player to An",true)]
    [MenuItem(Menu+"Move Player to Bus",true)]
    private static bool CanMove()=>AtHome&&!GameFlowUI.IsBlockingGameplay;
    [MenuItem(Menu+"Reload Home and Keep Preview Progress",true)]
    private static bool CanReload()=>AtHome;
}
