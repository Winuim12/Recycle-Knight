using RecycleKnight.Prototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editor-only debug menus share the existing isolated recycling save session.
public static class CraftingDebugTools
{
    private const string Menu="Recycle Knight/Debug/Crafting/";
    private static bool AtHome=>EditorApplication.isPlaying&&SceneManager.GetActiveScene().name=="HCMUTHome";
    [MenuItem(Menu+"Add 100 of Each Material and 100 Points",false,1)]
    public static void Grant()
    {
        if(!AtHome)return;
        RecyclingDebugTools.BeginIsolatedSession();
        var state=PrototypeRunState.GetOrCreate();var save=state.Capture();
        save.points=Mathf.Min(1000000,save.points+100);state.Restore(save);
        for(int i=0;i<4;i++)
        {
            int amount=Mathf.Min(100,1000000-state.Inventory.Quantity(CraftingRecipes.MaterialIds[i],"material"));
            if(amount>0)state.Inventory.Add(CraftingRecipes.MaterialIds[i],CraftingRecipes.MaterialNames[i],"material",amount);
        }
        state.Save();GameFeedback.Notify("DEBUG: crafting materials +100 each, points +100. Test save is isolated.");
        Debug.Log("Crafting debug: unlock crafting through the specialist lesson or Quest 5 debug preset; the tube recipe is free. Drag its materials and keep hammering against gauge decay until green. Stop Play or End Debug Session to discard test progress.");
    }
    [MenuItem(Menu+"Add 100 of Each Material and 100 Points",true)]
    private static bool CanGrant()=>AtHome;
    [MenuItem(Menu+"Move Player to Crafting Station",false,2)]
    public static void Move()
    {
        if(!AtHome)return;
        var station=Object.FindAnyObjectByType<CraftingStation2D>();var player=Object.FindAnyObjectByType<PlayerMovement2D>();
        if(station==null||player==null)return;
        var point=station.InteractionPoint+Vector2.down*.85f;
        player.transform.position=point;var body=player.GetComponent<Rigidbody2D>();
        if(body!=null){body.position=point;body.linearVelocity=Vector2.zero;}
        Physics2D.SyncTransforms();GameFeedback.Notify("DEBUG: focus Game view and press E to open crafting.");
    }
    [MenuItem(Menu+"Move Player to Crafting Station",true)]
    private static bool CanMove()=>AtHome;
    [MenuItem(Menu+"End Debug Session (Restore Original Progress)",false,3)]
    public static void End()=>RecyclingDebugTools.End();
    [MenuItem(Menu+"End Debug Session (Restore Original Progress)",true)]
    private static bool CanEnd()=>EditorApplication.isPlaying;
}
