using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    public sealed class QuestOneController : MonoBehaviour
    {
        public static bool CinematicActive {get;internal set;}
        public static bool HasTalkPriority=>(QuestOneHome2D.Active!=null&&QuestOneHome2D.Active.CanTalk)||QuestTwoHome2D.HasTalkPriority||QuestThreeHome2D.HasTalkPriority||QuestFourHome2D.HasTalkPriority||QuestFiveHome2D.HasTalkPriority||QuestSixHome2D.HasTalkPriority||QuestEightHome2D.HasTalkPriority;
        public static bool CanUse(string feature)
        {
            var g=PrototypeRunState.GetOrCreate().Guidance;
            if(!g.Enabled)return true;
            return feature=="tree"?g.treeUnlocked:feature=="crafting"?g.craftingUnlocked:feature=="autosorter"?g.autosorterUnlocked:false;
        }
        public static bool ReplacesIntroduction(string scene)
        {
            var g=PrototypeRunState.GetOrCreate().Guidance;
            return g.Enabled&&(scene=="HCMUTHome"||scene=="PrototypeMap");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics(){CinematicActive=false;QuestOneHome2D.Active=null;}
        private void Awake()=>SceneManager.sceneLoaded+=Loaded;
        private void Loaded(Scene scene,LoadSceneMode mode)
        {
            StopAllCoroutines();CinematicActive=false;
            if(!PrototypeRunState.GetOrCreate().Guidance.Enabled||GameFlowUI.SuppressStory)return;
            StartCoroutine(Install(scene));
        }
        private IEnumerator Install(Scene scene)
        {
            yield return null;
            while(TravelTransitionUI.IsLoading||OpeningComicUI.IsOpen)yield return null;
            if(!scene.IsValid()||!scene.isLoaded)yield break;
            if(scene.name=="HCMUTHome")new GameObject("Quest 1 — home guidance").AddComponent<QuestOneHome2D>();
            if(scene.name=="PrototypeMap"&&!PrototypeRunState.GetOrCreate().Guidance.tutorialDone)
                new GameObject("Quest 1 — Map 1 tutorial").AddComponent<MapOneTutorial2D>();
        }
        private void OnDestroy(){SceneManager.sceneLoaded-=Loaded;CinematicActive=false;}
    }
}
