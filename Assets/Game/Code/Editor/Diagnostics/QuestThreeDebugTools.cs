using UnityEditor;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;

public static class QuestThreeDebugTools
{
    private const string Menu="Recycle Knight/Debug/Quest 3/";
    [MenuItem(Menu+"Preview Second Return (Isolated Save)",false,1)]
    public static void Preview()
    {
        if(!EditorApplication.isPlaying)return;
        RecyclingDebugTools.BeginIsolatedSession();var state=PrototypeRunState.GetOrCreate();state.NewCampaign(state.FemalePlayer);
        var save=state.Capture();save.guidance.arrived=save.guidance.companionParked=save.guidance.briefed=save.guidance.tutorialDone=true;
        save.guidance.map1Runs=2;save.guidance.recyclingQuestStep=6;
        state.Restore(save);state.Save();GameFlowUI.PrepareVerification();GameFlowUI.SuppressStory=false;
        SceneManager.LoadScene("HCMUTHome");
    }
    [MenuItem(Menu+"End Preview and Restore Campaign",false,2)]
    public static void End()=>QuestOneDebugTools.EndPreview();
    [MenuItem(Menu+"Preview Second Return (Isolated Save)",true)]
    [MenuItem(Menu+"End Preview and Restore Campaign",true)]
    private static bool CanUse()=>EditorApplication.isPlaying;
}
