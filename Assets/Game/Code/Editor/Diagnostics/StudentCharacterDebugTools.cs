using UnityEditor;
using UnityEngine;
using RecycleKnight.Prototype;

public static class StudentCharacterDebugTools
{
    private const string Menu="Recycle Knight/Debug/Player Character/";
    private static void Select(bool female)
    {
        if(!EditorApplication.isPlaying)return;
        RecyclingDebugTools.BeginIsolatedSession();PrototypeRunState.GetOrCreate().SetFemalePlayer(female);
        var rig=Object.FindAnyObjectByType<ModularStudentRig2D>();if(rig!=null)Selection.activeGameObject=rig.gameObject;
        Debug.Log("DEBUG character: "+(female?"female":"male")+". Uses isolated debug save; stop Play to restore campaign.");
    }
    [MenuItem(Menu+"Female Student (Isolated)")] public static void Female()=>Select(true);
    [MenuItem(Menu+"Male Student (Isolated)")] public static void Male()=>Select(false);
    [MenuItem(Menu+"Female Student (Isolated)",true)]
    [MenuItem(Menu+"Male Student (Isolated)",true)] private static bool CanUse()=>EditorApplication.isPlaying;
}
