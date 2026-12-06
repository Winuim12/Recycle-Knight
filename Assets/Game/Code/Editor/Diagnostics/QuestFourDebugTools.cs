using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;

// Editor-only commands; all preview progression uses the shared temporary save.
[InitializeOnLoad]
public static class QuestFourDebugTools
{
    private const string Menu="Recycle Knight/Debug/Quest 4/";
    private static bool moveAfterLoad;
    private static double moveDeadline;
    private static bool AtHome=>EditorApplication.isPlaying&&SceneManager.GetActiveScene().name=="HCMUTHome";
    static QuestFourDebugTools()=>EditorApplication.update+=FinishPreviewLoad;

    [MenuItem(Menu+"Start Lesson With Fertilizer (Isolated Save)",false,1)]
    public static void StartLesson()=>Preview(false,false,false);
    [MenuItem(Menu+"Start Lesson Without Fertilizer (Isolated Save)",false,2)]
    public static void StartWithoutFertilizer()=>Preview(true,false,false);
    [MenuItem(Menu+"Preview Already Clean Tree (Isolated Save)",false,3)]
    public static void AlreadyClean()=>Preview(false,true,false);
    [MenuItem(Menu+"Preview Golden Apple Conversation (Isolated Save)",false,4)]
    public static void AppleConversation()=>Preview(false,true,true);

    private static void Preview(bool noFertilizer,bool restored,bool closing)
    {
        if(!EditorApplication.isPlaying)return;
        RecyclingDebugTools.BeginIsolatedSession();
        var state=PrototypeRunState.GetOrCreate();state.NewCampaign(state.FemalePlayer);
        var save=state.Capture();var g=save.guidance;
        g.arrived=g.companionParked=g.briefed=g.tutorialDone=true;
        g.map1Runs=2;g.recyclingQuestStep=6;g.specialistQuestStep=6;
        g.treeUnlocked=g.craftingUnlocked=true;g.treeQuestStep=closing?3:0;
        save.treeRestored=restored;save.fertilizer=noFertilizer?0:10;save.goldenApples=closing?1:0;
        if(noFertilizer)
        {
            var items=new List<SavedWaste>();
            for(int i=0;i<10;i++)items.Add(new SavedWaste{id="q4-debug:"+Guid.NewGuid().ToString("N"),name="Banana peel",category=2});
            save.bag=items.ToArray();
        }
        state.Restore(save);state.Save();GameFlowUI.PrepareVerification();GameFlowUI.SuppressStory=false;
        moveAfterLoad=true;moveDeadline=EditorApplication.timeSinceStartup+30;
        SceneManager.LoadScene("HCMUTHome");
    }
    private static void FinishPreviewLoad()
    {
        if(!moveAfterLoad)return;
        if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup>moveDeadline){moveAfterLoad=false;return;}
        if(!AtHome||UnityEngine.Object.FindAnyObjectByType<QuestFourHome2D>()==null)return;
        moveAfterLoad=false;MoveToBinh();
        GameFeedback.Notify("DEBUG Quest 4: press E near Bình. Preview progress uses an isolated save.");
    }

    [MenuItem(Menu+"Add 10 Fertilizer",false,20)]
    public static void AddFertilizer()=>RecyclingDebugTools.AddFertilizer();

    [MenuItem(Menu+"Move Player to Binh",false,21)]
    public static void MoveToBinh()
    {
        if(!AtHome||QuestDialogueUI.IsOpen||GameFlowUI.IsBlockingGameplay)return;
        var player=UnityEngine.Object.FindAnyObjectByType<PlayerMovement2D>();StationGuideNPC2D binh=null;
        foreach(var guide in UnityEngine.Object.FindObjectsByType<StationGuideNPC2D>())
            if(guide.role==StationGuideNPC2D.GuideRole.Tree){binh=guide;break;}
        if(player==null||binh==null||player.ActionLocked)return;
        RecyclingDebugTools.BeginIsolatedSession();
        var footprint=player.GetComponent<Collider2D>();
        Vector2 offset=footprint!=null?(Vector2)player.transform.TransformVector(footprint.offset):Vector2.zero;
        Vector3 destination=Vector3.zero;bool found=false;
        for(int ring=0;ring<3&&!found;ring++)for(int i=0;i<16&&!found;i++)
        {
            float angle=-Mathf.PI*.5f+i*Mathf.PI/8;
            var candidate=binh.transform.position+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle))*(.8f+ring*.25f);
            bool clear=true;
            foreach(var collider in Physics2D.OverlapCircleAll((Vector2)candidate+offset,.15f))
                if(!collider.isTrigger&&!collider.transform.IsChildOf(player.transform)){clear=false;break;}
            if(clear){destination=candidate;found=true;}
        }
        if(!found){GameFeedback.Notify("DEBUG: no clear space beside Bình. Walk to him manually.");return;}
        player.transform.position=destination;
        var body=player.GetComponent<Rigidbody2D>();if(body!=null){body.position=destination;body.linearVelocity=Vector2.zero;}
        player.Face(binh.transform.position-destination);Physics2D.SyncTransforms();
    }

    [MenuItem(Menu+"End Preview and Restore Campaign",false,40)]
    public static void End(){moveAfterLoad=false;QuestOneDebugTools.EndPreview();}
    [MenuItem(Menu+"Start Lesson With Fertilizer (Isolated Save)",true)]
    [MenuItem(Menu+"Start Lesson Without Fertilizer (Isolated Save)",true)]
    [MenuItem(Menu+"Preview Already Clean Tree (Isolated Save)",true)]
    [MenuItem(Menu+"Preview Golden Apple Conversation (Isolated Save)",true)]
    [MenuItem(Menu+"End Preview and Restore Campaign",true)]
    private static bool CanPreview()=>EditorApplication.isPlaying;
    [MenuItem(Menu+"Add 10 Fertilizer",true)]
    private static bool CanAdd()=>AtHome&&!QuestDialogueUI.IsOpen;
    [MenuItem(Menu+"Move Player to Binh",true)]
    private static bool CanMove()=>AtHome&&!QuestDialogueUI.IsOpen&&!GameFlowUI.IsBlockingGameplay;
}
