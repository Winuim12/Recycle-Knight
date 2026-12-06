using UnityEditor;
using RecycleKnight.Prototype;

public static class OpeningComicDebugTools
{
    private const string Menu="Recycle Knight/Debug/Opening Comic/";
    [MenuItem(Menu+"Replay at Title")] public static void Replay()=>OpeningComicUI.Show();
    [MenuItem(Menu+"Replay at Title",true)] private static bool CanReplay()=>EditorApplication.isPlaying&&GameFlowUI.IsTitle;
}
