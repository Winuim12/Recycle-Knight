using UnityEngine;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(PolygonCollider2D))]
    public sealed class AcidPool2D : MonoBehaviour
    {
        public int shape;
        public Map2CleanupArt art;
        private CleanupRestoration2D restoration;
        private readonly SpriteRenderer[] layers = new SpriteRenderer[3];
        private SpriteRenderer bubbles;
        public PolygonCollider2D Footprint { get; private set; }
        public float Progress => restoration != null ? restoration.Displayed : 0f;
        public int CurrentDamage => DamageAt(Progress);
        public static int DamageAt(float progress) => progress >= 0.8f ? 0 : progress >= 0.5f ? 1 : 2;
        public void Configure(CleanupRestoration2D source) => restoration = source;
        public static Vector2[] Points(int shape)
        {
            if(shape==1)return new[]{new Vector2(-1.15f,0.1f),new Vector2(-0.85f,0.4f),new Vector2(-0.2f,0.38f),new Vector2(0.4f,0.28f),new Vector2(0.95f,0.28f),new Vector2(1.15f,-0.15f),new Vector2(0.8f,-0.48f),new Vector2(0.15f,-0.25f),new Vector2(-0.65f,-0.25f),new Vector2(-1.15f,-0.1f)};
            if(shape==2)return new[]{new Vector2(-0.65f,-0.65f),new Vector2(-0.9f,-0.3f),new Vector2(-0.7f,0.1f),new Vector2(-0.2f,0.2f),new Vector2(-0.35f,0.65f),new Vector2(0,0.85f),new Vector2(0.55f,0.65f),new Vector2(0.65f,0.2f),new Vector2(0.45f,-0.1f),new Vector2(0.65f,-0.6f),new Vector2(0.15f,-0.9f)};
            return new[]{new Vector2(-0.85f,0),new Vector2(-0.6f,0.45f),new Vector2(0,0.58f),new Vector2(0.65f,0.42f),new Vector2(0.95f,0),new Vector2(0.6f,-0.43f),new Vector2(0,-0.55f),new Vector2(-0.6f,-0.4f)};
        }
        private void Awake()
        {
            if(art==null)art=Map2CleanupArt.Load();
            Footprint=GetComponent<PolygonCollider2D>();Footprint.isTrigger=true;
            if(Footprint.pathCount==0||Footprint.points.Length<3)Footprint.points=Points(shape);
            for(int stage=0;stage<3;stage++)
            {
                var host=new GameObject(new[]{"Acid","Diluted","Clean shallow water"}[stage]);host.transform.SetParent(transform,false);
                layers[stage]=host.AddComponent<SpriteRenderer>();layers[stage].sprite=art.Pool(shape,stage);
                layers[stage].sharedMaterial=art.shared.material;layers[stage].sortingOrder=-9998+stage;
            }
            var bubbleHost=new GameObject("Acid bubbles");bubbleHost.transform.SetParent(transform,false);
            bubbles=bubbleHost.AddComponent<SpriteRenderer>();bubbles.sharedMaterial=art.shared.material;bubbles.sortingOrder=-9995;
            UpdateVisual();
        }
        private void Update()=>UpdateVisual();
        private void UpdateVisual()
        {
            if(bubbles==null)return;
            float p=Progress;
            layers[1].color=new Color(1,1,1,Mathf.Clamp01(p/0.5f));
            layers[2].color=new Color(1,1,1,Mathf.InverseLerp(0.5f,0.8f,p));
            bubbles.sprite=art.Effect(2,(int)(Time.time*6)%4);
            bubbles.color=new Color(1,1,1,1-Mathf.Clamp01(p/0.8f));
        }
        public bool Touches(Collider2D body) => isActiveAndEnabled && Footprint != null && Footprint.enabled &&
            body != null && body.enabled && Footprint.Distance(body).isOverlapped;
        private void OnTriggerEnter2D(Collider2D other)=>other.GetComponentInParent<PlayerAcidExposure2D>()?.Contact(this);
        private void OnTriggerStay2D(Collider2D other)=>other.GetComponentInParent<PlayerAcidExposure2D>()?.Contact(this);
        private void OnTriggerExit2D(Collider2D other)=>other.GetComponentInParent<PlayerAcidExposure2D>()?.Leave(this);
        private void OnGUI()
        {
            var player=SceneReferences.Find<PlayerHealth2D>();var camera=Camera.main;
            if(player==null||camera==null||GameFlowUI.IsBlockingGameplay||Vector2.Distance(player.transform.position,transform.position)>4.5f)return;
            var point=camera.WorldToScreenPoint(transform.position+Vector3.up*0.7f);if(point.z<0)return;
            GUI.Box(new Rect(point.x-72,Screen.height-point.y-14,144,28),CurrentDamage==0?"SAFE WATER":CurrentDamage==1?"DILUTED ACID  1 / s":"ACID  2 / s");
        }
    }
}
