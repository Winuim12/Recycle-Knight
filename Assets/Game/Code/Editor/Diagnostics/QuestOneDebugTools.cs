using UnityEditor;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;

public static class QuestOneDebugTools
{
    private const string Menu="Recycle Knight/Debug/Quest 1/";
    [MenuItem(Menu+"Start Opening (Isolated Save)",false,1)]
    public static void StartOpening()
    {
        if(!EditorApplication.isPlaying)return;
        RecyclingDebugTools.BeginIsolatedSession();
        var state=PrototypeRunState.GetOrCreate();state.NewCampaign(state.FemalePlayer);
        GameFlowUI.PrepareVerification();GameFlowUI.SuppressStory=false;
        SceneManager.LoadScene("HCMUTHome");
    }
    [MenuItem(Menu+"End Preview and Restore Campaign",false,2)]
    public static void EndPreview()
    {
        if(!EditorApplication.isPlaying)return;
        RecyclingDebugTools.End();GameFlowUI.PrepareVerification();GameFlowUI.SuppressStory=false;
        SceneManager.LoadScene("HCMUTHome");
    }
    [MenuItem(Menu+"Start Opening (Isolated Save)",true)]
    [MenuItem(Menu+"End Preview and Restore Campaign",true)]
    private static bool CanUse()=>EditorApplication.isPlaying;
}
