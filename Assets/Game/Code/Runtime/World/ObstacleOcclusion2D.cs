using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(900)]
    public sealed class ObstacleOcclusion2D : MonoBehaviour
    {
        [Range(0,1)]public float bottomOpacity=.8f;
        [Range(0,1)]public float topOpacity=.2f;
        [Min(.01f)]public float fadeDuration=.18f;
        private sealed class Part
        {
            public Renderer renderer;
            public Material[] original, faded;
            public MaterialPropertyBlock saved=new MaterialPropertyBlock(),block=new MaterialPropertyBlock();
            public bool swapped;
        }
        private readonly List<Part> parts=new List<Part>();
        private readonly List<Material> ownedMaterials=new List<Material>();
        private float amount,nextCheck;
        private bool obscured;
        public static ObstacleOcclusion2D Ensure(GameObject root)
        {
            if(!Application.isPlaying||root==null||root.GetComponentInParent<PlayerMovement2D>()!=null||root.GetComponentInParent<TargetHealth2D>()!=null)return null;
            var existing=root.GetComponentInParent<ObstacleOcclusion2D>();
            return existing!=null?existing:root.AddComponent<ObstacleOcclusion2D>();
        }
        private void Start()
        {
            foreach(var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if(!renderer.enabled)continue;
                if(!(renderer is SpriteRenderer)&&!(renderer is MeshRenderer))continue;
                if(renderer.GetComponentInParent<PlayerMovement2D>()!=null||renderer.GetComponentInParent<TargetHealth2D>()!=null)continue;
                // Do not fade UI fonts or full-ground geometry through a scenery parent.
                if(renderer.GetComponent<TextMesh>()!=null)continue;
                parts.Add(new Part{renderer=renderer,original=renderer.sharedMaterials});
            }
        }
        private static void Sort(Renderer renderer,out int layer,out int order)
        {
            int id=renderer.sortingLayerID;order=renderer.sortingOrder;
            for(var t=renderer.transform;t!=null;t=t.parent)
            {
                var group=t.GetComponent<SortingGroup>();
                if(group==null||!group.enabled)continue;
                id=group.sortingLayerID;order=group.sortingOrder;
            }
            layer=SortingLayer.GetLayerValueFromID(id);
        }
        private bool Detect()
        {
            var player=OcclusionSceneSystem2D.PlayerRenderer;
            if(player==null||OcclusionSceneSystem2D.Samples.Count==0)return false;
            Sort(player,out int playerLayer,out int playerOrder);
            foreach(var part in parts)
            {
                var renderer=part.renderer;
                if(renderer==null||!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
                var a=renderer.bounds;var b=player.bounds;
                if(a.max.x<b.min.x||a.min.x>b.max.x||a.max.y<b.min.y||a.min.y>b.max.y)continue;
                Sort(renderer,out int layer,out int order);
                if(layer<playerLayer||(layer==playerLayer&&order<=playerOrder))continue;
                foreach(var point in OcclusionSceneSystem2D.Samples)
                    if(OcclusionGeometry2D.Covers(renderer,point,part.original))return true;
            }
            return false;
        }
        private void LateUpdate()
        {
            if(Time.unscaledTime>=nextCheck){nextCheck=Time.unscaledTime+.06f;obscured=Detect();}
            amount=Mathf.MoveTowards(amount,obscured?1:0,Time.deltaTime/Mathf.Max(.01f,fadeDuration));
            foreach(var part in parts)
            {
                if(part.renderer==null)continue;
                if(amount<=0){Restore(part);continue;}
                if(!part.swapped&&!Swap(part))continue;
                var bounds=part.renderer.bounds;
                part.renderer.GetPropertyBlock(part.block);
                part.block.SetFloat("_OcclusionAmount",amount);
                part.block.SetFloat("_OcclusionBottom",bottomOpacity);
                part.block.SetFloat("_OcclusionTop",topOpacity);
                part.block.SetFloat("_OcclusionMinY",bounds.min.y);
                part.block.SetFloat("_OcclusionMaxY",Mathf.Max(bounds.min.y+.01f,bounds.max.y));
                part.renderer.SetPropertyBlock(part.block);
            }
        }
        private bool Swap(Part part)
        {
            if(part.faded==null)
            {
                var template=GameAssets.Load<Material>(part.renderer is SpriteRenderer?"OcclusionSprite":"OcclusionMesh");
                if(template==null)return false;
                part.faded=new Material[part.original.Length];
                for(int i=0;i<part.faded.Length;i++)
                {
                    var material=new Material(template){name="Scenery visibility "+part.renderer.name,hideFlags=HideFlags.DontSave};
                    var original=part.original[i];
                    if(original!=null)
                    {
                        string property=original.HasProperty("_MainTex")?"_MainTex":original.HasProperty("_BaseMap")?"_BaseMap":null;
                        if(property!=null)
                        {
                            material.SetTexture("_MainTex",original.GetTexture(property));
                            material.SetTextureScale("_MainTex",original.GetTextureScale(property));material.SetTextureOffset("_MainTex",original.GetTextureOffset(property));
                        }
                        var colour=original.HasProperty("_Color")?original.GetColor("_Color"):original.HasProperty("_BaseColor")?original.GetColor("_BaseColor"):Color.white;
                        material.SetColor("_Color",colour);
                    }
                    part.faded[i]=material;ownedMaterials.Add(material);
                }
            }
            part.renderer.GetPropertyBlock(part.saved);
            part.renderer.sharedMaterials=part.faded;part.swapped=true;return true;
        }
        private static void Restore(Part part)
        {
            if(!part.swapped||part.renderer==null)return;
            part.renderer.sharedMaterials=part.original;part.renderer.SetPropertyBlock(part.saved);part.swapped=false;
        }
        private void OnDisable(){foreach(var part in parts)Restore(part);amount=0;obscured=false;}
        private void OnDestroy(){foreach(var part in parts)Restore(part);foreach(var material in ownedMaterials)if(material!=null)Destroy(material);}
    }
}
