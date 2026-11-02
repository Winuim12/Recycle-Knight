using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;

// Editor-only previews share RecyclingDebugTools' original-campaign snapshot and temp save.
[InitializeOnLoad]
public static class QuestCraftingDebugTools
{
    private const string Q5="Recycle Knight/Debug/Quest 5/";
    private const string Q6="Recycle Knight/Debug/Quest 6/";
    private static bool pendingMove;
    private static double moveDeadline;
    private static bool AtHome=>EditorApplication.isPlaying&&SceneManager.GetActiveScene().name=="HCMUTHome";
    static QuestCraftingDebugTools()=>EditorApplication.update+=FinishLoad;

    [MenuItem(Q5+"Start Lesson With Materials (Isolated Save)",false,1)]
    public static void StartFive()=>Preview(5,0,true);
    [MenuItem(Q5+"Start Lesson Without Materials (Isolated Save)",false,2)]
    public static void StartFiveEmpty()=>Preview(5,0,false);
    [MenuItem(Q5+"Jump to Forging Practice (Isolated Save)",false,3)]
    public static void ForgePractice()=>Preview(5,2,true);
    [MenuItem(Q5+"Preview Equipment Conversation (Isolated Save)",false,4)]
    public static void EquipmentConversation()=>Preview(5,3,true);
    [MenuItem(Q5+"Preview Map 1 Victory Objective (Isolated Save)",false,5)]
    public static void VictoryObjective()=>Preview(5,4,true);

    [MenuItem(Q6+"Start Quest With Materials (Isolated Save)",false,1)]
    public static void StartSix()=>Preview(6,0,true);
    [MenuItem(Q6+"Start Quest Without Materials (Isolated Save)",false,2)]
    public static void StartSixEmpty()=>Preview(6,0,false);
    [MenuItem(Q6+"Jump to Material Hand-In (Isolated Save)",false,3)]
    public static void HandIn()=>Preview(6,1,true);
    [MenuItem(Q6+"Resume Accepted Materials and Travel (Isolated Save)",false,4)]
    public static void OutwardTrip()=>Preview(6,2,false);
    [MenuItem(Q6+"Preview Kneeling Construction (Isolated Save)",false,5)]
    public static void Kneeling()=>Preview(6,3,false);
    [MenuItem(Q6+"Preview Machine Explanation (Isolated Save)",false,6)]
    public static void Explanation()=>Preview(6,4,false);
    [MenuItem(Q6+"Preview Return Walk (Isolated Save)",false,7)]
    public static void ReturnWalk()=>Preview(6,5,false);

    private static void Preview(int quest,int step,bool materials)
    {
        if(!EditorApplication.isPlaying)return;
        RecyclingDebugTools.BeginIsolatedSession();
        var state=PrototypeRunState.GetOrCreate();state.NewCampaign(state.FemalePlayer);
        var save=state.Capture();var g=save.guidance;
        g.arrived=g.companionParked=g.briefed=g.tutorialDone=true;
        g.map1Runs=2;g.recyclingQuestStep=6;g.specialistQuestStep=6;
        g.treeQuestStep=4;save.treeRestored=true;
        g.treeUnlocked=g.craftingUnlocked=true;
        g.craftingQuestStep=quest==5?step:4;
        g.autosorterQuestStep=quest==6?step:0;
        save.map1=quest==6;save.autosorterBuilt=quest==6&&step>=4;
        g.autosorterUnlocked=save.autosorterBuilt;
        var backpack=new List<BackpackItem>();
        if(materials)
        {
            var recipe=CraftingRecipes.Find(quest==5?"plastic-tube":"autosorting-machine");
            for(int i=0;i<4;i++)if(recipe.cost[i]>0)
                backpack.Add(new BackpackItem{id=CraftingRecipes.MaterialIds[i],name=CraftingRecipes.MaterialNames[i],kind="material",quantity=recipe.cost[i]});
        }
        if(quest==5&&step==3)
            backpack.Add(new BackpackItem{id="plastic-tube",name="Plastic tube",kind="weapon",quantity=1});
        save.backpack=backpack.ToArray();
        // Post-hand-in Quest6 presets deliberately have no ingredients: their checkpoint
        // represents an already-accepted payment, not a second free material grant.
        if(!materials&&step<2)
        {
            var trash=new List<SavedWaste>();string[] names={"Used mask","Plastic bottle","Banana peel","Used battery"};
            for(int category=0;category<4;category++)for(int i=0;i<20;i++)
                trash.Add(new SavedWaste{id="q"+quest+"-debug:"+Guid.NewGuid().ToString("N"),name=names[category],category=category});
            save.bag=trash.ToArray();
        }
        state.Restore(save);state.Save();GameFlowUI.PrepareVerification();GameFlowUI.SuppressStory=false;
        pendingMove=true;moveDeadline=EditorApplication.timeSinceStartup+30;
        SceneManager.LoadScene("HCMUTHome");
    }
    private static void FinishLoad()
    {
        if(!pendingMove)return;
        if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup>moveDeadline){pendingMove=false;return;}
        if(!AtHome||UnityEngine.Object.FindAnyObjectByType<QuestFiveHome2D>()==null||
            UnityEngine.Object.FindAnyObjectByType<QuestSixHome2D>()==null)return;
        if(TryMoveToChau())
        {pendingMove=false;GameFeedback.Notify("DEBUG: quest preview loaded beside Châu. Progress uses an isolated save.");}
    }

    [MenuItem(Q5+"Add Materials and Recycling Points",false,20)]
    [MenuItem(Q6+"Add Materials and Recycling Points",false,20)]
    public static void Grant()=>CraftingDebugTools.Grant();
    [MenuItem(Q5+"Move Player to Chau",false,21)]
    [MenuItem(Q6+"Move Player to Chau",false,21)]
    public static void Move()=>TryMoveToChau();
    private static bool TryMoveToChau()
    {
        if(!AtHome||GameFlowUI.IsBlockingGameplay||QuestDialogueUI.IsOpen)return false;
        var player=UnityEngine.Object.FindAnyObjectByType<PlayerMovement2D>();StationGuideNPC2D chau=null;
        foreach(var guide in UnityEngine.Object.FindObjectsByType<StationGuideNPC2D>())
            if(guide.role==StationGuideNPC2D.GuideRole.Crafting){chau=guide;break;}
        if(player==null||chau==null||player.ActionLocked||!player.enabled)return false;
        var footprint=player.GetComponent<Collider2D>();
        Vector2 offset=footprint!=null?(Vector2)player.transform.TransformVector(footprint.offset):Vector2.zero;
        for(int ring=0;ring<4;ring++)for(int i=0;i<16;i++)
        {
            float angle=-Mathf.PI*.5f+i*Mathf.PI/8;
            var position=chau.transform.position+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle))*(.8f+ring*.18f);
            bool clear=true;
            foreach(var c in Physics2D.OverlapCircleAll((Vector2)position+offset,.15f))
                if(!c.isTrigger&&!c.transform.IsChildOf(player.transform)){clear=false;break;}
            if(!clear)continue;
            RecyclingDebugTools.BeginIsolatedSession();player.transform.position=position;
            var body=player.GetComponent<Rigidbody2D>();if(body!=null){body.position=position;body.linearVelocity=Vector2.zero;}
            player.Face(chau.transform.position-position);Physics2D.SyncTransforms();return true;
        }
        return false;
    }
    [MenuItem(Q5+"End Preview and Restore Campaign",false,40)]
    [MenuItem(Q6+"End Preview and Restore Campaign",false,40)]
    public static void End(){pendingMove=false;QuestOneDebugTools.EndPreview();}

    [MenuItem(Q5+"Start Lesson With Materials (Isolated Save)",true)]
    [MenuItem(Q5+"Start Lesson Without Materials (Isolated Save)",true)]
    [MenuItem(Q5+"Jump to Forging Practice (Isolated Save)",true)]
    [MenuItem(Q5+"Preview Equipment Conversation (Isolated Save)",true)]
    [MenuItem(Q5+"Preview Map 1 Victory Objective (Isolated Save)",true)]
    [MenuItem(Q6+"Start Quest With Materials (Isolated Save)",true)]
    [MenuItem(Q6+"Start Quest Without Materials (Isolated Save)",true)]
    [MenuItem(Q6+"Jump to Material Hand-In (Isolated Save)",true)]
    [MenuItem(Q6+"Resume Accepted Materials and Travel (Isolated Save)",true)]
    [MenuItem(Q6+"Preview Kneeling Construction (Isolated Save)",true)]
    [MenuItem(Q6+"Preview Machine Explanation (Isolated Save)",true)]
    [MenuItem(Q6+"Preview Return Walk (Isolated Save)",true)]
    [MenuItem(Q5+"End Preview and Restore Campaign",true)]
    [MenuItem(Q6+"End Preview and Restore Campaign",true)]
    private static bool CanPreview()=>EditorApplication.isPlaying;
    [MenuItem(Q5+"Add Materials and Recycling Points",true)]
    [MenuItem(Q6+"Add Materials and Recycling Points",true)]
    private static bool CanGrant()=>AtHome&&!QuestDialogueUI.IsOpen;
    [MenuItem(Q5+"Move Player to Chau",true)]
    [MenuItem(Q6+"Move Player to Chau",true)]
    private static bool CanUseHome()=>AtHome&&!GameFlowUI.IsBlockingGameplay;
}
