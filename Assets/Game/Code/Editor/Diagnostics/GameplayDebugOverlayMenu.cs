using UnityEditor;
using RecycleKnight.Prototype;

[InitializeOnLoad]
public static class GameplayDebugOverlayMenu
{
    private const string Menu="Recycle Knight/Debug/Overlay/";
    private const string BottomKey="RecycleKnight.DebugOverlay.Bottom";
    private const string MapKey="RecycleKnight.DebugOverlay.MapStats";
    static GameplayDebugOverlayMenu(){Restore();EditorApplication.playModeStateChanged+=state=>Restore();}
    private static void Restore()
    {
        GameplayDebugOverlay.ShowBottomNotifications=EditorPrefs.GetBool(BottomKey,false);
        GameplayDebugOverlay.ShowMapStatistics=EditorPrefs.GetBool(MapKey,false);
    }
    [MenuItem(Menu+"Show Bottom Notifications",false,1)]
    public static void Bottom(){EditorPrefs.SetBool(BottomKey,!GameplayDebugOverlay.ShowBottomNotifications);Restore();}
    [MenuItem(Menu+"Show Seed and Restoration",false,2)]
    public static void Map(){EditorPrefs.SetBool(MapKey,!GameplayDebugOverlay.ShowMapStatistics);Restore();}
    [MenuItem(Menu+"Show Bottom Notifications",true)]
    private static bool BottomChecked(){UnityEditor.Menu.SetChecked(Menu+"Show Bottom Notifications",GameplayDebugOverlay.ShowBottomNotifications);return true;}
    [MenuItem(Menu+"Show Seed and Restoration",true)]
    private static bool MapChecked(){UnityEditor.Menu.SetChecked(Menu+"Show Seed and Restoration",GameplayDebugOverlay.ShowMapStatistics);return true;}
}
