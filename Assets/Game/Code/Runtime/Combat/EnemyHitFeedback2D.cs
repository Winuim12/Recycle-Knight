using UnityEngine;

namespace RecycleKnight.Prototype
{
    // A separate colour layer leaves warning tints/animation ownership on the actor.
    // On a hit, a short pose copy squashes, leans away and shakes while the white flash plays on top of it.
    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(SpriteRenderer),typeof(TargetHealth2D))]
    public sealed class EnemyHitFeedback2D : MonoBehaviour
    {
        private const float ReactionDuration = .26f;
        private SpriteRenderer source, overlay, pose;
        private Transform poseRoot;
        private TargetHealth2D health;
        private MaterialPropertyBlock properties;
        private static readonly int Flash = Shader.PropertyToID("_Flash");
        private float reactionStart = -1f;
        private Vector2 hitDirection = Vector2.right;
        private bool hidSource;
        private void Awake()
        {
            source=GetComponent<SpriteRenderer>(); health=GetComponent<TargetHealth2D>();
            poseRoot=new GameObject("Enemy hit pose").transform;poseRoot.SetParent(transform,false);
            pose=poseRoot.gameObject.AddComponent<SpriteRenderer>();pose.enabled=false;
            var material=GameAssets.Load<Material>("EnemyHitFlash");
            if(material==null)return;
            var child=new GameObject("Enemy hurt overlay");child.transform.SetParent(poseRoot,false);
            overlay=child.AddComponent<SpriteRenderer>();overlay.sharedMaterial=material;
            overlay.enabled=false;properties=new MaterialPropertyBlock();
        }
        // Bosses keep their authored animation; only ordinary enemies play the recoil pose.
        public void React(Vector2 direction)
        {
            if(GetComponent<BossEnemy2D>()!=null)return;
            reactionStart=Time.time;
            if(direction.sqrMagnitude>.0001f)hitDirection=direction.normalized;
        }
        private static void Mirror(SpriteRenderer from,SpriteRenderer to)
        {
            to.sprite=from.sprite;to.flipX=from.flipX;to.flipY=from.flipY;to.drawMode=from.drawMode;
            if(from.drawMode!=SpriteDrawMode.Simple)to.size=from.size;
            to.sortingLayerID=from.sortingLayerID;
        }
        private void LateUpdate()
        {
            float t=reactionStart<0f?1f:(Time.time-reactionStart)/ReactionDuration;
            bool reacting=t<1f&&health.CurrentHealth>0&&(source.enabled||hidSource);
            if(reacting)
            {
                Mirror(source,pose);pose.sharedMaterial=source.sharedMaterial;
                pose.sortingOrder=source.sortingOrder;pose.color=source.color;
                float fade=1f-t;
                float squash=Mathf.Sin(t*Mathf.PI*2.4f)*fade*.17f;
                float side=hitDirection.x<0f?-1f:1f;
                poseRoot.localScale=new Vector3(1f+squash,1f-squash,1f);
                poseRoot.localRotation=Quaternion.Euler(0f,0f,-side*14f*fade*fade);
                poseRoot.localPosition=(Vector3)(hitDirection*.07f*fade)+new Vector3(Mathf.Sin(t*55f)*.035f*fade,0f,0f);
                pose.enabled=true;
                if(source.enabled){source.enabled=false;hidSource=true;}
            }
            else EndReaction();
            if(overlay==null)return;
            var shown=reacting?pose:source;
            overlay.enabled=shown.enabled && health.CurrentHealth>0 && health.IsHitFlashing;
            if(!overlay.enabled)return;
            Mirror(shown,overlay);overlay.sortingOrder=shown.sortingOrder+1;
            overlay.color=new Color(1,1,1,shown.color.a);
            properties.Clear();properties.SetFloat(Flash,Mathf.Clamp01(health.HitFlashStrength*2));
            overlay.SetPropertyBlock(properties);
        }
        private void EndReaction()
        {
            reactionStart=-1f;
            if(pose!=null)pose.enabled=false;
            if(poseRoot!=null){poseRoot.localPosition=Vector3.zero;poseRoot.localRotation=Quaternion.identity;poseRoot.localScale=Vector3.one;}
            if(hidSource){source.enabled=true;hidSource=false;}
        }
        private void OnDisable(){EndReaction();if(overlay!=null)overlay.enabled=false;}
    }
}
