using RecycleKnight.Prototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AutosorterDebugTools
{
    private const string Menu="Recycle Knight/Debug/Autosorter/";
    private static bool AtHome=>EditorApplication.isPlaying&&SceneManager.GetActiveScene().name=="HCMUTHome";
    [MenuItem(Menu+"Add Build Resources and Points",false,1)]
    public static void Grant()=>CraftingDebugTools.Grant();
    [MenuItem(Menu+"Move Player to Platform",false,2)]
    public static void Move()
    {
        if(!AtHome)return;var platform=Object.FindAnyObjectByType<AutosorterStation2D>();var player=Object.FindAnyObjectByType<PlayerMovement2D>();
        if(platform==null||player==null)return;var point=platform.InteractionPoint+Vector2.down*.6f;
        player.transform.position=point;var body=player.GetComponent<Rigidbody2D>();
        if(body!=null){body.position=point;body.linearVelocity=Vector2.zero;}Physics2D.SyncTransforms();
        GameFeedback.Notify("DEBUG: visual platform only. Start Quest 6 and give materials to Châu at the forge.");
    }
    [MenuItem(Menu+"Reset Machine and Design (Debug Only)",false,3)]
    public static void Reset()
    {
        if(!AtHome)return;RecyclingDebugTools.BeginIsolatedSession();
        var state=PrototypeRunState.GetOrCreate();var save=state.Capture();save.autosorterBuilt=false;
        save.knownRecipes=System.Array.FindAll(save.knownRecipes,r=>r!="autosorting-machine");
        state.Restore(save);state.Save();GameFeedback.Notify("DEBUG: platform reset in isolated test session.");
    }
    [MenuItem(Menu+"End Debug Session (Restore Original Progress)",false,20)]
    public static void End()=>RecyclingDebugTools.End();
    [MenuItem(Menu+"Add Build Resources and Points",true)]
    [MenuItem(Menu+"Move Player to Platform",true)]
    [MenuItem(Menu+"Reset Machine and Design (Debug Only)",true)]
    [MenuItem(Menu+"End Debug Session (Restore Original Progress)",true)]
    private static bool CanUse()=>AtHome;
}
