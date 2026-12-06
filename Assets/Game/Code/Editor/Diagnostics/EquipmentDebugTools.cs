using RecycleKnight.Prototype;
using UnityEngine;
using UnityEditor;

public static class EquipmentDebugTools
{
    private const string Menu="Recycle Knight/Debug/Equipment/";
    [MenuItem(Menu+"Grant All Weapons and Armor",false,1)]
    public static void Grant()
    {
        if(!EditorApplication.isPlaying)return;RecyclingDebugTools.BeginIsolatedSession();
        var state=PrototypeRunState.GetOrCreate();
        foreach(var r in CraftingRecipes.All)
            if(r.kind!="machine"&&state.Inventory.Quantity(r.id,r.kind)==0)state.Inventory.Add(r.id,r.name,r.kind,1);
        state.Save();GameFeedback.Notify("DEBUG: equipment added to Backpack. E away from stations opens inventory.");
    }
    private static void Equip(string id)
    {
            if(!EditorApplication.isPlaying)return;
        Grant();var r=CraftingRecipes.Find(id);var state=PrototypeRunState.GetOrCreate();
        foreach(var item in state.Inventory.Items)if(item.id==id){state.TryEquipItem(item.Key,r.kind);break;}
        GameFeedback.Notify("DEBUG: equipped "+r.name+". Armor swaps do not refill spent points.");
    }
    [MenuItem(Menu+"Equip/Plastic Tube")] public static void Tube()=>Equip("plastic-tube");
    [MenuItem(Menu+"Equip/Recycled Broom")] public static void Broom()=>Equip("recycle-broom");
    [MenuItem(Menu+"Equip/Mighty Sword")] public static void Sword()=>Equip("mighty-sword");
    [MenuItem(Menu+"Equip/Air Gun")] public static void Gun()=>Equip("air-gun");
    [MenuItem(Menu+"Equip/Plastic Armor")] public static void Plastic()=>Equip("plastic-armor");
    [MenuItem(Menu+"Equip/Metal Armor")] public static void Metal()=>Equip("metal-armor");
    [MenuItem(Menu+"Equip/Energy Armor")] public static void Energy()=>Equip("energy-armor");
    [MenuItem(Menu+"Apply 20 Damage From Nearest Enemy",false,20)]
    public static void Hit()
    {
        if(!EditorApplication.isPlaying)return;RecyclingDebugTools.BeginIsolatedSession();
        var player=Object.FindAnyObjectByType<PlayerHealth2D>();
        if(player==null){Debug.Log("Equipment debug hit requires a combat map, not safe home.");return;}
        TargetHealth2D nearest=null;float distance=float.PositiveInfinity;
        foreach(var target in Object.FindObjectsByType<TargetHealth2D>())
        {
            float d=(target.transform.position-player.transform.position).sqrMagnitude;
            if(d<distance){distance=d;nearest=target;}
        }
        player.TakeDamage(20,nearest);
        Debug.Log("DEBUG: requested20damage; ordinary invincibility/menu/armor rules apply. Energy reflection targets the nearest enemy if one exists.");
    }
    [MenuItem(Menu+"Refill Armor (Debug Only)",false,21)]
    public static void Refill()
    {
        if(!EditorApplication.isPlaying)return;RecyclingDebugTools.BeginIsolatedSession();
        var state=PrototypeRunState.GetOrCreate();state.EndEquipmentRun();
        if(Object.FindAnyObjectByType<PlayerHealth2D>()!=null)state.BeginEquipmentRun();
        GameFeedback.Notify("DEBUG: armor refilled in the isolated test session.");
    }
    [MenuItem(Menu+"End Debug Session (Restore Original Progress)",false,40)]
    public static void End()=>RecyclingDebugTools.End();
    [MenuItem(Menu+"Grant All Weapons and Armor",true)]
    [MenuItem(Menu+"Equip/Plastic Tube",true)]
    [MenuItem(Menu+"Equip/Recycled Broom",true)]
    [MenuItem(Menu+"Equip/Mighty Sword",true)]
    [MenuItem(Menu+"Equip/Air Gun",true)]
    [MenuItem(Menu+"Equip/Plastic Armor",true)]
    [MenuItem(Menu+"Equip/Metal Armor",true)]
    [MenuItem(Menu+"Equip/Energy Armor",true)]
    [MenuItem(Menu+"Apply 20 Damage From Nearest Enemy",true)]
    [MenuItem(Menu+"Refill Armor (Debug Only)",true)]
    [MenuItem(Menu+"End Debug Session (Restore Original Progress)",true)]
    private static bool CanUse()=>EditorApplication.isPlaying;
}
