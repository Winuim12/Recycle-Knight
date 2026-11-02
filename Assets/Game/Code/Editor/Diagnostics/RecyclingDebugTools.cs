using System;
using System.Collections.Generic;
using System.IO;
using RecycleKnight.Prototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editor-only inventory injection. No cheats or debug inputs are compiled into a player build.
[InitializeOnLoad]
public static class RecyclingDebugTools
{
    private const string Menu = "Recycle Knight/Debug/Recycling/";
    private const string ActiveKey = "RecycleKnight.RecyclingDebug.Active";
    private const string SnapshotKey = "RecycleKnight.RecyclingDebug.Snapshot";
    private const string PreviousPathKey = "RecycleKnight.RecyclingDebug.PreviousSavePath";
    private static readonly string[,] Names =
    {
        { "Used mask", "Used tissues" }, { "Plastic bottle", "Crushed can" },
        { "Banana peel", "Apple core" }, { "Used battery", "Broken bulb" }
    };
    private static bool Active => SessionState.GetBool(ActiveKey, false);
    private static string DebugPath => Path.GetFullPath("Library/RecyclingDebug/campaign-debug.json");
    private static bool AtHome => EditorApplication.isPlaying && SceneManager.GetActiveScene().name == "HCMUTHome";

    static RecyclingDebugTools()
    {
        // Re-establish isolation immediately after a script/domain reload in Play mode.
        if (Active && EditorApplication.isPlayingOrWillChangePlaymode) GameSave.OverridePath = DebugPath;
        EditorApplication.update += KeepDebugSaveIsolated;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode || !Active) return;
            // Keep the debug path through OnApplicationQuit; restore it only after Play stops.
            RestorePreviousPath(); ClearSession();
        };
    }
    private static void KeepDebugSaveIsolated()
    {
        if (Active && EditorApplication.isPlayingOrWillChangePlaymode) GameSave.OverridePath = DebugPath;
    }
    private static void Begin()
    {
        if (Active) { GameSave.OverridePath = DebugPath; return; }
        var state = PrototypeRunState.GetOrCreate();
        SessionState.SetString(SnapshotKey, JsonUtility.ToJson(state.Capture()));
        SessionState.SetString(PreviousPathKey, GameSave.OverridePath ?? "");
        SessionState.SetBool(ActiveKey, true);
        GameSave.OverridePath = DebugPath;
    }
    public static void BeginIsolatedSession() => Begin();
    private static void RestorePreviousPath()
    {
        string previous = SessionState.GetString(PreviousPathKey, "");
        GameSave.OverridePath = string.IsNullOrEmpty(previous) ? null : previous;
    }
    private static void ClearSession()
    {
        SessionState.SetBool(ActiveKey, false);
        SessionState.EraseString(SnapshotKey); SessionState.EraseString(PreviousPathKey);
    }
    private static void Add(bool balanced)
    {
        if (!AtHome) return;
        Begin();
        var state = PrototypeRunState.GetOrCreate(); var save = state.Capture();
        var items = new List<SavedWaste>(save.bag); var random = new System.Random(Guid.NewGuid().GetHashCode());
        int requested = balanced ? 40 : 20;
        int amount = Mathf.Min(requested, 512 - items.Count);
        for (int i = 0; i < amount; i++)
        {
            int category = balanced ? i % 4 : random.Next(4), variant = random.Next(2);
            items.Add(new SavedWaste { id = "debug:" + Guid.NewGuid().ToString("N"), name = Names[category, variant], category = category });
        }
        save.bag = items.ToArray(); state.Restore(save); state.Save();
        GameFeedback.Notify("DEBUG: added " + amount + " trash items. Test saves are isolated from your campaign.");
        Debug.Log("Recycling debug: added " + amount + " items to the bag. Debug save: " + DebugPath +
            ". Stop Play or choose End Debug Session to discard test progress.");
    }
    [MenuItem(Menu + "Add 20 Random Trash Items", false, 1)]
    public static void AddRandom() => Add(false);
    [MenuItem(Menu + "Add 10 Items Per Category (40 Total)", false, 2)]
    public static void AddBalanced() => Add(true);
    [MenuItem(Menu + "Add 20 Random Trash Items", true)]
    [MenuItem(Menu + "Add 10 Items Per Category (40 Total)", true)]
    private static bool CanAdd() => AtHome;

    [MenuItem("Recycle Knight/Debug/Golden Tree/Add 10 Fertilizer", false, 1)]
    public static void AddFertilizer()
    {
        if (!AtHome) return;
        Begin();
        var state = PrototypeRunState.GetOrCreate(); var save = state.Capture();
        save.fertilizer = Mathf.Min(1000000, save.fertilizer + 10);
        state.Restore(save); state.Save();
        GameFeedback.Notify("DEBUG: added 10 fertilizer. Test progress is isolated from your campaign.");
    }
    [MenuItem("Recycle Knight/Debug/Golden Tree/Add 10 Fertilizer", true)]
    private static bool CanAddFertilizer() => AtHome;

    [MenuItem("Recycle Knight/Debug/Golden Tree/Move Player to Tree", false, 2)]
    public static void MoveToTree()
    {
        if (!AtHome) return;
        var tree = UnityEngine.Object.FindAnyObjectByType<MagicalTree2D>();
        var player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement2D>();
        if (tree == null || player == null) return;
        Vector2 position = (Vector2)tree.transform.position + Vector2.down * 1.5f;
        player.transform.position = position;
        var body = player.GetComponent<Rigidbody2D>();
        if (body != null) { body.position = position; body.linearVelocity = Vector2.zero; }
        Physics2D.SyncTransforms();
        GameFeedback.Notify("DEBUG: hold E to clean the tree; press E when restored to tend it.");
    }
    [MenuItem("Recycle Knight/Debug/Golden Tree/Move Player to Tree", true)]
    private static bool CanMoveToTree() => AtHome;

    [MenuItem("Recycle Knight/Debug/Golden Tree/End Debug Session (Restore Original Progress)", false, 3)]
    public static void EndTreeDebug() => End();
    [MenuItem("Recycle Knight/Debug/Golden Tree/End Debug Session (Restore Original Progress)", true)]
    private static bool CanEndTreeDebug() => CanEnd();

    [MenuItem(Menu + "Move Player to Station", false, 20)]
    public static void MoveToStation()
    {
        if (!AtHome) return;
        var player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement2D>();
        var station = UnityEngine.Object.FindAnyObjectByType<HomeStation2D>();
        if (player == null || station == null) return;
        Vector2 position = (Vector2)station.transform.position + Vector2.down * .8f;
        player.transform.position = position;
        var body = player.GetComponent<Rigidbody2D>();
        if (body != null) { body.position = position; body.linearVelocity = Vector2.zero; }
        Physics2D.SyncTransforms();
        GameFeedback.Notify("DEBUG: click the Game view and press E to open the station.");
    }
    [MenuItem(Menu + "Move Player to Station", true)]
    private static bool CanMove() => AtHome;

    [MenuItem(Menu + "End Debug Session (Restore Original Progress)", false, 40)]
    public static void End()
    {
        if (!EditorApplication.isPlaying || !Active) return;
        // Restore the original in-memory campaign before allowing normal saves again.
        var snapshot = JsonUtility.FromJson<CampaignSave>(SessionState.GetString(SnapshotKey, ""));
        PrototypeRunState.GetOrCreate().Restore(snapshot);
        UnityEngine.Object.FindAnyObjectByType<PlayerHealth2D>()?.RefreshPermanentHealthBonus();
        RestorePreviousPath(); ClearSession();
        GameFeedback.Notify("Debug session ended. Original bag and campaign progress restored.");
    }
    [MenuItem(Menu + "End Debug Session (Restore Original Progress)", true)]
    private static bool CanEnd() => EditorApplication.isPlaying && Active;
}
