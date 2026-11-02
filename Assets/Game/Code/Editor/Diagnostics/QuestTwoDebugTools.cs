using System.Collections.Generic;
using UnityEditor;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;

public static class QuestTwoDebugTools
{
    private const string Menu="Recycle Knight/Debug/Quest 2/";
    [MenuItem(Menu+"Preview First Return With Trash (Isolated Save)",false,1)]
    public static void PreviewWithTrash()=>Preview(true);
    [MenuItem(Menu+"Preview First Return Empty Bag (Isolated Save)",false,2)]
    public static void PreviewEmpty()=>Preview(false);
    private static void Preview(bool trash)
    {
        if(!EditorApplication.isPlaying)return;
        RecyclingDebugTools.BeginIsolatedSession();
        var state=PrototypeRunState.GetOrCreate();state.NewCampaign(state.FemalePlayer);
        var save=state.Capture();
        save.guidance.arrived=save.guidance.companionParked=save.guidance.briefed=save.guidance.tutorialDone=true;
        save.guidance.map1Runs=1;
        if(trash)
        {
            string[] names={"Used mask","Plastic bottle","Banana peel","Used battery"};var items=new List<SavedWaste>();
            for(int category=0;category<4;category++)for(int i=0;i<10;i++)
                items.Add(new SavedWaste{id="q2-debug:"+category+":"+i,name=names[category],category=category});
            save.bag=items.ToArray();
        }
        state.Restore(save);state.Save();GameFlowUI.PrepareVerification();GameFlowUI.SuppressStory=false;
        SceneManager.LoadScene("HCMUTHome");
    }
    [MenuItem(Menu+"End Preview and Restore Campaign",false,3)]
    public static void End()=>QuestOneDebugTools.EndPreview();
    [MenuItem(Menu+"Preview First Return With Trash (Isolated Save)",true)]
    [MenuItem(Menu+"Preview First Return Empty Bag (Isolated Save)",true)]
    [MenuItem(Menu+"End Preview and Restore Campaign",true)]
    private static bool CanUse()=>EditorApplication.isPlaying;
}
