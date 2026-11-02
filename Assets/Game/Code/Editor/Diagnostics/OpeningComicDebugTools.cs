using UnityEditor;
using UnityEngine;
using RecycleKnight.Prototype;

public static class OpeningComicDebugTools
{
    private const string Menu="Recycle Knight/Debug/Opening Comic/";
    [MenuItem(Menu+"Replay at Title")] public static void Replay()=>OpeningComicUI.Show();
    [MenuItem(Menu+"Reset First-Launch Flag")]
    public static void ResetSeen()
    {
        OpeningComicUI.ForgetFirstLaunch();
        Debug.Log("Opening comic first-launch preference cleared. Campaign save is unchanged. Open TitleMenu in Play to see it automatically.");
    }
    [MenuItem(Menu+"Replay at Title",true)] private static bool CanReplay()=>EditorApplication.isPlaying&&GameFlowUI.IsTitle;
}
