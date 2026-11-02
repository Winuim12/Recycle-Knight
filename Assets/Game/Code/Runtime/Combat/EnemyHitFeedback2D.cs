using UnityEngine;

namespace RecycleKnight.Prototype
{
    // A separate colour layer leaves warning tints/animation ownership on the actor.
    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(SpriteRenderer),typeof(TargetHealth2D))]
    public sealed class EnemyHitFeedback2D : MonoBehaviour
    {
        private SpriteRenderer source, overlay;
        private TargetHealth2D health;
        private MaterialPropertyBlock properties;
        private static readonly int Flash = Shader.PropertyToID("_Flash");
        private void Awake()
        {
            source=GetComponent<SpriteRenderer>(); health=GetComponent<TargetHealth2D>();
            var material=GameAssets.Load<Material>("EnemyHitFlash");
            if(material==null)return;
            var child=new GameObject("Enemy hurt overlay");child.transform.SetParent(transform,false);
            overlay=child.AddComponent<SpriteRenderer>();overlay.sharedMaterial=material;
            overlay.enabled=false;properties=new MaterialPropertyBlock();
        }
        private void LateUpdate()
        {
            if(overlay==null)return;
            overlay.enabled=source.enabled && health.CurrentHealth>0 && health.IsHitFlashing;
            if(!overlay.enabled)return;
            overlay.sprite=source.sprite;overlay.flipX=source.flipX;overlay.flipY=source.flipY;
            overlay.drawMode=source.drawMode;
            if(source.drawMode!=SpriteDrawMode.Simple)overlay.size=source.size;
            overlay.sortingLayerID=source.sortingLayerID;overlay.sortingOrder=source.sortingOrder+1;
            overlay.color=new Color(1,1,1,source.color.a);
            properties.Clear();properties.SetFloat(Flash,Mathf.Clamp01(health.HitFlashStrength*2));
            overlay.SetPropertyBlock(properties);
        }
        private void OnDisable(){if(overlay!=null)overlay.enabled=false;}
    }
}
