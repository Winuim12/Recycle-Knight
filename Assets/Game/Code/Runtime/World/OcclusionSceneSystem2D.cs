using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(800)]
    public sealed class OcclusionSceneSystem2D : MonoBehaviour
    {
        private static OcclusionSceneSystem2D instance;
        private static readonly List<Vector2> samples=new List<Vector2>(24);
        private PlayerMovement2D player;
        public static SpriteRenderer PlayerRenderer {get;private set;}
        internal static IReadOnlyList<Vector2> Samples=>samples;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset(){instance=null;PlayerRenderer=null;samples.Clear();OcclusionGeometry2D.Clear();}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if(instance==null)new GameObject("Scenery visibility").AddComponent<OcclusionSceneSystem2D>();
        }
        private void Awake()
        {
            if(instance!=null&&instance!=this){Destroy(gameObject);return;}
            instance=this;DontDestroyOnLoad(gameObject);SceneManager.sceneLoaded+=Loaded;
        }
        private void Loaded(Scene scene,LoadSceneMode mode)=>StartCoroutine(Register(scene));
        private IEnumerator Register(Scene scene)
        {
            yield return null;
            if(!scene.IsValid()||!scene.isLoaded)yield break;
            foreach(var root in scene.GetRootGameObjects())
            {
                foreach(var item in root.GetComponentsInChildren<CampusBuildingVisual>(true))ObstacleOcclusion2D.Ensure(item.gameObject);
                foreach(var item in root.GetComponentsInChildren<CampusProp2D>(true))ObstacleOcclusion2D.Ensure(item.gameObject);
                foreach(var item in root.GetComponentsInChildren<CleanupRestorableProp2D>(true))ObstacleOcclusion2D.Ensure(item.gameObject);
                foreach(var collider in root.GetComponentsInChildren<Collider2D>(true))
                {
                    if(collider.isTrigger||collider.GetComponentInParent<PlayerMovement2D>()!=null||collider.GetComponentInParent<TargetHealth2D>()!=null)continue;
                    var candidate=collider.gameObject;
                    if(candidate.GetComponentInParent<ObstacleOcclusion2D>()!=null)continue;
                    if(candidate.GetComponentsInChildren<Renderer>(true).Length>0)ObstacleOcclusion2D.Ensure(candidate);
                    else if(candidate.transform.parent!=null&&candidate.transform.parent.GetComponent<Renderer>()!=null)
                        ObstacleOcclusion2D.Ensure(candidate.transform.parent.gameObject);
                }
            }
        }
        private void LateUpdate()
        {
            samples.Clear();
            if(player==null)player=SceneReferences.Find<PlayerMovement2D>();
            PlayerRenderer=player!=null?player.GetComponent<SpriteRenderer>():null;
            if(PlayerRenderer==null||!PlayerRenderer.enabled||PlayerRenderer.sprite==null)return;
            var bounds=PlayerRenderer.sprite.bounds;
            for(int row=0;row<6;row++)for(int col=0;col<4;col++)
            {
                var local=new Vector2(Mathf.Lerp(bounds.min.x,bounds.max.x,(col+.5f)/4),Mathf.Lerp(bounds.min.y,bounds.max.y,(row+.5f)/6));
                var point=OcclusionGeometry2D.SpritePoint(PlayerRenderer,local);
                if(OcclusionGeometry2D.Covers(PlayerRenderer,point))samples.Add(point);
            }
        }
        private void OnDestroy()
        {
            SceneManager.sceneLoaded-=Loaded;
            if(instance==this){instance=null;PlayerRenderer=null;samples.Clear();OcclusionGeometry2D.Clear();}
        }
    }
}
