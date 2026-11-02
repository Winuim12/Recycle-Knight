using UnityEditor;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;
public static class DiamondTreeDebugTools
{
    private const string Menu="Recycle Knight/Debug/Golden Tree/";
    [MenuItem(Menu+"Preview 9 of 10 Fertilizers (Isolated Save)",false,10)]public static void Nine()=>Preview(false);
    [MenuItem(Menu+"Preview Diamond Tree and Apples (Isolated Save)",false,11)]public static void Diamond()=>Preview(true);
    private static void Preview(bool upgraded)
    {
        if(!CanUse())return;
        RecyclingDebugTools.BeginIsolatedSession();var state=PrototypeRunState.GetOrCreate();var save=state.Capture();
        save.treeRestored=true;save.treeFertilizerApplications=upgraded?10:9;save.fertilizer=System.Math.Max(10,save.fertilizer);
        if(upgraded)save.diamondApples=System.Math.Max(3,save.diamondApples);
        var g=save.guidance;g.arrived=g.companionParked=g.briefed=g.tutorialDone=true;
        g.recyclingQuestStep=g.specialistQuestStep=6;g.treeUnlocked=true;g.treeQuestStep=4;
        state.Restore(save);state.Save();RecyclingDebugTools.MoveToTree();
    }
    [MenuItem(Menu+"Preview 9 of 10 Fertilizers (Isolated Save)",true)]
    [MenuItem(Menu+"Preview Diamond Tree and Apples (Isolated Save)",true)]
    private static bool CanUse()=>EditorApplication.isPlaying&&SceneManager.GetActiveScene().name=="HCMUTHome"&&!GameFlowUI.IsBlockingGameplay;
}
