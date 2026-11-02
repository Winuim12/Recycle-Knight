using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    // Initial six-part body: play the existing authored poses. New rig/motion decisions stay deferred.
    [DefaultExecutionOrder(150),DisallowMultipleComponent,RequireComponent(typeof(SpriteRenderer))]
    public sealed class ModularStudent2D : MonoBehaviour
    {
        private SpriteRenderer source;
        private ModularStudentArt art;
        private SpriteRenderer[] layers;
        private GameObject body;
        private SortingGroup sorting;
        private bool previousForceRenderingOff;
        private Sprite lastSprite;
        private ModularStudentArt.Pose pose;
        private readonly Sprite[] replacements=new Sprite[6];
        private MaterialPropertyBlock properties;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSubscriptions()=>SceneManager.sceneLoaded-=Install;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()=>SceneManager.sceneLoaded+=Install;
        private static void Install(Scene scene,LoadSceneMode mode)
        {
            if(GameAssets.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt")!=null)return;
            foreach(var player in Object.FindObjectsByType<PlayerMovement2D>())
                if(player.gameObject.scene==scene&&player.GetComponent<ModularStudent2D>()==null)player.gameObject.AddComponent<ModularStudent2D>();
        }
        private void Awake()
        {
            source=GetComponent<SpriteRenderer>();previousForceRenderingOff=source.forceRenderingOff;
            // Fresh independently drawn modules supersede source-silhouette mesh separation.
            if(GameAssets.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt")!=null)return;
            art=GameAssets.Load<ModularStudentArt>("Characters/ModularStudentArt");
            // Never hide the working original behind legacy/failed geometry assets.
            if(art==null||art.formatVersion<2||art.bodyPrefab==null)return;
            body=Instantiate(art.bodyPrefab,transform,false);body.name="Modular Body";
            sorting=body.GetComponent<SortingGroup>();layers=new SpriteRenderer[6];
            for(int i=0;i<layers.Length;i++)
            {
                var child=body.transform.Find(((ModularStudentArt.BodyPart)i).ToString());
                if(child!=null)layers[i]=child.GetComponent<SpriteRenderer>();
            }
            properties=new MaterialPropertyBlock();
        }
        public SpriteRenderer Part(ModularStudentArt.BodyPart part)=>layers!=null?layers[(int)part]:null;
        // For later attachment/replacement work; no equipment swapping rules are enabled in this pass.
        public void SetPartOverride(ModularStudentArt.BodyPart part,Sprite sprite)=>replacements[(int)part]=sprite;
        private void LateUpdate()
        {
            if(source==null||body==null||layers==null)return;
            if(lastSprite!=source.sprite){lastSprite=source.sprite;pose=art.Find(lastSprite);}
            bool modular=pose!=null;
            source.forceRenderingOff=modular||previousForceRenderingOff;
            source.GetPropertyBlock(properties);
            sorting.sortingLayerID=source.sortingLayerID;sorting.sortingOrder=source.sortingOrder;
            for(int i=0;i<layers.Length;i++)
            {
                var layer=layers[i];if(layer==null)continue;
                int index=i;
                // Mirrored side views swap anatomical arm ownership as well as their artwork.
                if(pose!=null&&pose.facing==StudentFacing.Right&&source.flipX)
                {if(i==3)index=4;else if(i==4)index=3;}
                var sprite=replacements[i]!=null?replacements[i]:modular?pose.parts[index]:null;
                layer.sprite=sprite;layer.enabled=modular&&source.enabled&&sprite!=null&&!previousForceRenderingOff;
                layer.color=source.color;layer.sharedMaterial=source.sharedMaterial;
                layer.flipX=source.flipX;layer.flipY=source.flipY;layer.sortingLayerID=source.sortingLayerID;layer.sortingOrder=0;
                layer.maskInteraction=source.maskInteraction;layer.SetPropertyBlock(properties);
            }
        }
        private void OnDisable()
        {
            if(source!=null)source.forceRenderingOff=previousForceRenderingOff;
            if(layers!=null)foreach(var layer in layers)if(layer!=null)layer.enabled=false;
        }
        private void OnDestroy(){if(body!=null)Destroy(body);}
    }
}

