using UnityEditor;
using UnityEngine;
using RecycleKnight.Prototype;

public static class ModularStudentDebugTools
{
    private const string Menu="Recycle Knight/Debug/Modular Character/";
    private static ModularStudentRig2D Player()=>Object.FindAnyObjectByType<ModularStudentRig2D>();
    [MenuItem(Menu+"Enable Free-Hand Visual Preview",false,0)] public static void Enable()
    {
        var p=Player();if(p==null)return;p.previewFreeHands=true;p.previewWeapon=ModularStudentRig2D.PreviewWeapon.None;p.previewAction=ModularStudentRig2D.PreviewAction.Live;
        Selection.activeGameObject=p.gameObject;
        Debug.Log("Modular preview: visual only. Equipment/save/stats unchanged. Inspect Player > Modular Body — Fresh Parts. Use the Modular Character debug menu for directions, actions and frame stepping.");
    }
    [MenuItem(Menu+"Return To Normal Gameplay Visuals",false,1)] public static void Live()
    {var p=Player();if(p==null)return;p.previewFreeHands=false;p.previewAction=ModularStudentRig2D.PreviewAction.Live;p.freezePreview=false;}
    private static void Action(ModularStudentRig2D.PreviewAction action)
    {var p=Player();if(p==null)return;p.previewFreeHands=true;p.previewAction=action;p.freezePreview=false;}
    [MenuItem(Menu+"Action/Live Empty Hands")] public static void Normal()
    {var p=Player();if(p!=null)p.previewWeapon=ModularStudentRig2D.PreviewWeapon.None;Action(ModularStudentRig2D.PreviewAction.Live);}
    [MenuItem(Menu+"Action/Idle")] public static void Idle()=>Action(ModularStudentRig2D.PreviewAction.Idle);
    [MenuItem(Menu+"Action/Walk")] public static void Walk()=>Action(ModularStudentRig2D.PreviewAction.Walk);
    [MenuItem(Menu+"Action/Punch")] public static void Punch()=>Action(ModularStudentRig2D.PreviewAction.Punch);
    [MenuItem(Menu+"Action/Pickup")] public static void Pickup()=>Action(ModularStudentRig2D.PreviewAction.Pickup);
    [MenuItem(Menu+"Action/Defeat (Visual Only)")] public static void Defeat()=>Action(ModularStudentRig2D.PreviewAction.Defeat);
    [MenuItem(Menu+"Action/Melee Swing")] public static void Swing()
    {var p=Player();if(p==null)return;if(p.previewWeapon==ModularStudentRig2D.PreviewWeapon.None||p.previewWeapon==ModularStudentRig2D.PreviewWeapon.AirGun)p.previewWeapon=ModularStudentRig2D.PreviewWeapon.MightySword;Action(ModularStudentRig2D.PreviewAction.Swing);}
    [MenuItem(Menu+"Action/Gun Fire")] public static void Fire()
    {var p=Player();if(p==null)return;p.previewWeapon=ModularStudentRig2D.PreviewWeapon.AirGun;Action(ModularStudentRig2D.PreviewAction.Fire);}
    private static void Weapon(ModularStudentRig2D.PreviewWeapon weapon)
    {var p=Player();if(p==null)return;p.previewFreeHands=true;p.previewWeapon=weapon;if(p.previewAction==ModularStudentRig2D.PreviewAction.Punch)p.previewAction=ModularStudentRig2D.PreviewAction.Idle;}
    [MenuItem(Menu+"Weapon/Empty Hand")] public static void Empty()=>Weapon(ModularStudentRig2D.PreviewWeapon.None);
    [MenuItem(Menu+"Weapon/Plastic Tube")] public static void Tube()=>Weapon(ModularStudentRig2D.PreviewWeapon.PlasticTube);
    [MenuItem(Menu+"Weapon/Recycled Broom")] public static void Broom()=>Weapon(ModularStudentRig2D.PreviewWeapon.RecycledBroom);
    [MenuItem(Menu+"Weapon/Mighty Sword")] public static void Sword()=>Weapon(ModularStudentRig2D.PreviewWeapon.MightySword);
    [MenuItem(Menu+"Weapon/Air Gun")] public static void Gun()=>Weapon(ModularStudentRig2D.PreviewWeapon.AirGun);
    private static void Armor(ModularStudentRig2D.PreviewArmor armor){var p=Player();if(p==null)return;p.previewFreeHands=true;p.previewArmor=armor;}
    [MenuItem(Menu+"Appearance/Shirt And Hair")] public static void Plain()=>Armor(ModularStudentRig2D.PreviewArmor.None);
    [MenuItem(Menu+"Appearance/Plastic Armor")] public static void Plastic()=>Armor(ModularStudentRig2D.PreviewArmor.Plastic);
    [MenuItem(Menu+"Appearance/Metal Armor")] public static void Metal()=>Armor(ModularStudentRig2D.PreviewArmor.Metal);
    [MenuItem(Menu+"Appearance/Energy Armor")] public static void Energy()=>Armor(ModularStudentRig2D.PreviewArmor.Energy);
    private static void Facing(StudentFacing facing)
    {var p=Player();if(p==null)return;p.previewFacing=facing;p.GetComponent<PlayerMovement2D>().Face(facing==StudentFacing.Up?Vector2.up:facing==StudentFacing.Down?Vector2.down:facing==StudentFacing.Left?Vector2.left:Vector2.right);}
    [MenuItem(Menu+"Facing/Down")] public static void Down()=>Facing(StudentFacing.Down);
    [MenuItem(Menu+"Facing/Up")] public static void Up()=>Facing(StudentFacing.Up);
    [MenuItem(Menu+"Facing/Right")] public static void Right()=>Facing(StudentFacing.Right);
    [MenuItem(Menu+"Facing/Left")] public static void Left()=>Facing(StudentFacing.Left);
    [MenuItem(Menu+"Frames/Pause Or Resume")] public static void Freeze(){var p=Player();if(p!=null)p.freezePreview=!p.freezePreview;}
    [MenuItem(Menu+"Frames/Next Pose")] public static void Next(){var p=Player();if(p==null)return;p.freezePreview=true;p.previewFrame=(p.previewFrame+1)%6;}
    [MenuItem(Menu+"Enable Free-Hand Visual Preview",true)]
    [MenuItem(Menu+"Return To Normal Gameplay Visuals",true)]
    private static bool CanUse()=>EditorApplication.isPlaying&&Player()!=null;
}
