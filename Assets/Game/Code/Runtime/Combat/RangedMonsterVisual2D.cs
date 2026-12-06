using UnityEngine;

namespace RecycleKnight.Prototype
{
    public sealed class RangedMonsterVisual2D : MonoBehaviour
    {
        private RangedEnemy2D enemy;
        private SpriteRenderer visual;
        private Map2CleanupArt art;
        public Vector2 Muzzle
        {
            get
            {
                var facing=StudentAnimationFrames.ResolveFacing(enemy.Facing);
                var offset=facing==StudentFacing.Up?new Vector2(0,0.85f):facing==StudentFacing.Down?new Vector2(0,0.3f):new Vector2(facing==StudentFacing.Left?-0.4f:0.4f,0.4f);
                return (Vector2)transform.position+offset;
            }
        }
        private void Awake()
        {
            enemy=GetComponent<RangedEnemy2D>();visual=GetComponent<SpriteRenderer>();art=Map2CleanupArt.Load();
            visual.drawMode=SpriteDrawMode.Simple;GetComponent<TargetHealth2D>().Defeated+=Defeated;
        }
        private void LateUpdate()
        {
            var facing=StudentAnimationFrames.ResolveFacing(enemy.Facing);
            int attackFrame = enemy.AttackFrame;
            int row=attackFrame>=0?2:GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude>0.02f?1:0;
            int frame=attackFrame>=0?attackFrame:(int)(Time.time*(row==1?8:4))%6;
            visual.sprite=art.Drum(facing,row,frame);visual.flipX=facing==StudentFacing.Left;
            visual.sortingOrder=Mathf.RoundToInt(-transform.position.y*100);
        }
        private void Defeated(TargetHealth2D health)
        {
            var host=new GameObject("Drum defeat");host.transform.position=transform.position;
            var sr=host.AddComponent<SpriteRenderer>();sr.sharedMaterial=art.shared.material;sr.sortingOrder=visual.sortingOrder;sr.flipX=visual.flipX;
            host.AddComponent<DrumDefeatVisual2D>().Initialize(art,StudentAnimationFrames.ResolveFacing(enemy.Facing),sr);
        }
    }
    public sealed class DrumDefeatVisual2D : MonoBehaviour
    {
        private Map2CleanupArt art;private StudentFacing facing;private SpriteRenderer visual;private float age;
        public void Initialize(Map2CleanupArt a,StudentFacing f,SpriteRenderer sr){art=a;facing=f;visual=sr;}
        private void Update()
        {
            age+=Time.deltaTime;visual.sprite=art.Drum(facing,3,Mathf.Min(5,(int)(age*10)));
            visual.color=new Color(1,1,1,Mathf.Clamp01((0.9f-age)/0.3f));if(age>0.9f)Destroy(gameObject);
        }
    }
}
