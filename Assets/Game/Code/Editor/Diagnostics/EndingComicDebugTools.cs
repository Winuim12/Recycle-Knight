using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;

[InitializeOnLoad]
public static class EndingComicDebugTools
{
    private const string Menu="Recycle Knight/Debug/Ending Comic/";
    private static bool pending;
    private static double deadline;
    private static bool CanReplay=>EditorApplication.isPlaying&&!TravelTransitionUI.IsLoading&&
        (GameFlowUI.IsTitle||SceneManager.GetActiveScene().name=="HCMUTHome")&&
        !QuestDialogueUI.IsOpen&&!QuestOneController.CinematicActive&&!HomeBusJourney2D.IsActive&&
        !PlayerInventoryUI.IsOpen&&!CraftingStation2D.AnyOpen&&MenusClosed;
    private static bool MenusClosed=>!(Object.FindAnyObjectByType<HomeStation2D>()?.IsOpen??false)&&
        !(Object.FindAnyObjectByType<HomeBusStop2D>()?.IsMenuOpen??false)&&
        !(Object.FindAnyObjectByType<MagicalTree2D>()?.IsOpen??false);
    static EndingComicDebugTools()=>EditorApplication.update+=FinishBossLoad;
    [MenuItem(Menu+"Replay Full Comic (No Save Changes)",false,1)] public static void Replay()=>Preview(0);
    [MenuItem(Menu+"Preview Campus Page (No Save Changes)",false,2)] public static void Campus()=>Preview(1);
    [MenuItem(Menu+"Preview Thank-You Page (No Save Changes)",false,3)] public static void Thanks()=>Preview(2);
    private static void Preview(int page)
    {
        if(!CanReplay)return;
        OpeningComicUI.CloseForVerification();EndingComicUI.Cancel();EndingComicUI.Show(false,page);
    }
    [MenuItem(Menu+"Preview Post-Boss E Trigger (Isolated Save)",false,10)]
    public static void PostBoss()
    {
        if(!EditorApplication.isPlaying||TravelTransitionUI.IsLoading)return;
        RecyclingDebugTools.BeginIsolatedSession();QuestDialogueUI.Cancel();GameFlowUI.PrepareVerification();
        pending=true;deadline=EditorApplication.timeSinceStartup+30;SceneManager.LoadScene("FinalBoss");
    }
    private static void FinishBossLoad()
    {
        if(!pending)return;
        if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup>deadline){pending=false;return;}
        if(SceneManager.GetActiveScene().name!="FinalBoss")return;
        var arena=Object.FindAnyObjectByType<BossArena2D>();if(arena==null||arena.boss==null)return;
        pending=false;arena.boss.TakeDamage(arena.boss.MaximumHealth);
        GameFeedback.Notify("DEBUG: isolated boss victory. After collapse, press E for the ending. End Preview restores your campaign.");
    }
    [MenuItem(Menu+"Close Comic Preview",false,20)] public static void Close()=>EndingComicUI.Cancel();
    [MenuItem(Menu+"End Preview and Restore Campaign",false,30)]
    public static void End(){pending=false;EndingComicUI.Cancel();QuestOneDebugTools.EndPreview();}
    [MenuItem(Menu+"Replay Full Comic (No Save Changes)",true)]
    [MenuItem(Menu+"Preview Campus Page (No Save Changes)",true)]
    [MenuItem(Menu+"Preview Thank-You Page (No Save Changes)",true)]
    private static bool ValidateReplay()=>CanReplay;
    [MenuItem(Menu+"Preview Post-Boss E Trigger (Isolated Save)",true)]
    [MenuItem(Menu+"End Preview and Restore Campaign",true)]
    private static bool ValidatePlay()=>EditorApplication.isPlaying&&!TravelTransitionUI.IsLoading;
    [MenuItem(Menu+"Close Comic Preview",true)] private static bool ValidateClose()=>EditorApplication.isPlaying&&EndingComicUI.IsOpen;
}
