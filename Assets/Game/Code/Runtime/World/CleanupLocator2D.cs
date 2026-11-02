using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class CleanupLocator2D : MonoBehaviour
    {
        private readonly System.Collections.Generic.List<WasteItem2D> targets=new System.Collections.Generic.List<WasteItem2D>();
        private QuestOneArt art;
        private int remaining;
        private float nextScan;
        private void Awake()=>art=QuestOneArt.Load();

        private void Update()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.25f;
            targets.Clear();
            remaining = 0;
            var scene = gameObject.scene;
            if (scene.name == "TitleMenu" || scene.name == "HCMUTHome" || scene.name == "FinalBoss") return;
            foreach (var item in SceneActors.Waste)
            {
                if (item.gameObject.scene != scene || !item.isActiveAndEnabled) continue;
                remaining++;
                if(targets.Count<2)targets.Add(item);
            }
        }

        private void OnGUI()
        {
            if(GameFlowUI.IsBlockingGameplay||MapOneTutorial2D.IsRunning||remaining==0||remaining>2)return;
            foreach(var target in targets)
                if(target!=null&&target.isActiveAndEnabled)QuestNavigation.Draw(null,target.transform.position,art);
        }
    }
}
